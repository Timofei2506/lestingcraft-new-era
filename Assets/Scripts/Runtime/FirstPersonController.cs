using System;
using UnityEngine;
using UnityEngine.InputSystem;
using LestingCraft.World;
using LestingCraft.Gameplay;
using LestingCraft.Presentation;

namespace LestingCraft.Runtime
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        public VoxelWorld World;
        public PrototypeGame Game;
        public Camera Camera;
        public bool Active;
        public bool Sprinting {get;private set;}
        public bool Crouching {get;private set;}
        public float GravityScale = 1f;
        public ushort Selected=BlockRegistry.StoneId;
        CharacterController controller;
        public bool TargetingAnimal {get;private set;}
        public bool HasTarget {get;private set;}
        public VoxelRaycast.Hit Target {get;private set;}
        float pitch,vertical;
        Vector3 spawn,impulse;
        // Feel-quality movement physics: coyote time (grace window after leaving the
        // ground), jump buffer (queue a jump pressed slightly before landing) and a
        // variable jump height (release space early to cut the ascent).
        const float CoyoteTime = .12f, JumpBuffer = .12f;
        // A single hit must never turn into a cross-map flight: the horizontal impulse is
        // hard-clamped and the upward part is folded into the ordinary vertical velocity.
        const float MaxKnockbackSpeed = 4.6f;
        float coyoteTimer, jumpBufferTimer, waterExitTimer;
        bool wasGrounded, jumpCutApplied, wasSwimming;
        float eyeOffsetCurrent = PlayerCapsule.EyeHeight;
        float landDip, stepAccum, bobPhase;

        public bool CreativeFlyActive {get;set;}
        float lastSpaceTapUnscaled = -10f;
        Vector3 flyVelocity;

        public bool ToggleCreativeFlight()
        {
            if(!Game||!Game.Session||!Game.Session.Creative)
            {
                CreativeFlyActive=false;
                return false;
            }
            CreativeFlyActive=!CreativeFlyActive;
            vertical=0f;
            flyVelocity=Vector3.zero;
            return CreativeFlyActive;
        }

        public static bool HasFootSupport(float x, float z, int supportY, float r, Func<int, int, int, ushort> getBlock)
        {
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    int bx = Mathf.FloorToInt(x + sx * r);
                    int bz = Mathf.FloorToInt(z + sz * r);
                    if (BlockRegistry.IsSolid(getBlock(bx, supportY, bz)))
                        return true;
                }
            return false;
        }

        /// <summary>Safe ledge-walk clamp while crouching: allows leaning to the block rim without falling off.</summary>
        public static Vector3 ClampLedgeStep(Vector3 pos, Vector3 deltaXZ, float halfSupport, Func<int, int, int, ushort> getBlock)
        {
            int supportY = Mathf.FloorToInt(pos.y - 0.15f);
            if (!HasFootSupport(pos.x, pos.z, supportY, halfSupport, getBlock))
                return deltaXZ;
            float dx = deltaXZ.x, dz = deltaXZ.z;
            if (Mathf.Abs(dx) > 1e-5f && !HasFootSupport(pos.x + dx, pos.z, supportY, halfSupport, getBlock))
                dx = 0f;
            if (Mathf.Abs(dz) > 1e-5f && !HasFootSupport(pos.x + dx, pos.z + dz, supportY, halfSupport, getBlock))
                dz = 0f;
            return new Vector3(dx, 0f, dz);
        }

        /// <summary>Hit reaction: bounded horizontal push plus a short lift, never a launch.</summary>
        public void Knockback(Vector3 force)
        {
            impulse=Vector3.ClampMagnitude(impulse+new Vector3(force.x,0f,force.z),MaxKnockbackSpeed);
            float lift=Mathf.Clamp(force.y,0f,2.2f);
            if(lift>0f&&!SwimmingNow)vertical=Mathf.Max(vertical,lift);
        }
        public bool SwimmingNow{get;private set;}

        /// <summary>Move together with a physical lift; performs CharacterController collision checks every frame.</summary>
        public void CarryByPlatform(Vector3 delta)
        {
            if(!controller)controller=GetComponent<CharacterController>();
            if(controller.enabled)controller.Move(delta);
            vertical=0;
        }

        public void TeleportSpawn(){if(!controller)controller=GetComponent<CharacterController>();controller.enabled=false;transform.position=spawn;controller.enabled=true;vertical=0;}
        public void SetCheckpoint(Vector3 p){spawn=p;}
        public void TeleportTo(Vector3 p,bool checkpoint=false){if(!controller)controller=GetComponent<CharacterController>();controller.enabled=false;transform.position=p;controller.enabled=true;vertical=0;if(checkpoint)spawn=p;}

        void Start(){controller=GetComponent<CharacterController>();spawn=transform.position;gameObject.AddComponent<LestingCraft.Presentation.BlockFeedback>().Initialize(this);}

        void Update()
        {
            TargetingAnimal=false;if(Game&&Game.Session&&Game.Session.Living)Game.Session.Living.Hint="";
            // Touch controls were part of the removed HUD; Android players use the on-screen
            // system keyboard/mouse layer provided by the OS for now (no custom HUD per brief).
            var keyboard=Keyboard.current;var mouse=Mouse.current;
            if(World==null||(keyboard==null&&mouse==null))return;

            bool escPressed=keyboard!=null&&keyboard.escapeKey.wasPressedThisFrame;
            bool ePressed=keyboard!=null&&keyboard.eKey.wasPressedThisFrame;
            bool spacePressed=keyboard!=null&&keyboard.spaceKey.wasPressedThisFrame;
            bool spaceHeld=keyboard!=null&&keyboard.spaceKey.isPressed;
            bool ctrlHeld=keyboard!=null&&(keyboard.leftCtrlKey.isPressed||keyboard.rightCtrlKey.isPressed);
            bool cHeld=keyboard!=null&&keyboard.cKey.isPressed;
            bool shiftHeld=keyboard!=null&&keyboard.leftShiftKey.isPressed;
            bool qPressed=keyboard!=null&&keyboard.qKey.wasPressedThisFrame;
            bool lmbPressed=mouse!=null&&mouse.leftButton.wasPressedThisFrame;
            bool lmbHeld=mouse!=null&&mouse.leftButton.isPressed;
            bool rmbPressed=mouse!=null&&mouse.rightButton.wasPressedThisFrame;
            bool mmbPressed=mouse!=null&&mouse.middleButton.wasPressedThisFrame;
            Vector2 rawLook=mouse!=null?mouse.delta.ReadValue():Vector2.zero;
            Vector2 rawMove=keyboard!=null?new Vector2((keyboard.dKey.isPressed?1f:0f)-(keyboard.aKey.isPressed?1f:0f),(keyboard.wKey.isPressed?1f:0f)-(keyboard.sKey.isPressed?1f:0f)):Vector2.zero;
            if(rawMove.sqrMagnitude>1f)rawMove.Normalize();

            // Esc toggles pause (cursor lock/release only — the foundation build has
            // no HUD or pause menu; the PLAY/EXIT main menu is the only UI). This must
            // run before the Active gate below, since pausing clears Active.
            if(escPressed&&Game)Game.TogglePause();

            // Single-world gate: inert in menus and while paused; active only in a ready world.
            if(!Active||!World.Ready){Sprinting=false;HasTarget=false;if(Game.Session)Game.Session.ResetMining();return;}


            var delta=rawLook;pitch=Mathf.Clamp(pitch-delta.y*LestingCraft.Presentation.VisualSettings.Current.Sensitivity,-85,85);
            transform.Rotate(0,delta.x*LestingCraft.Presentation.VisualSettings.Current.Sensitivity,0);Camera.transform.localRotation=Quaternion.Euler(pitch,0,0);

            var move=rawMove;

            // === CREATIVE FLIGHT (double-tap Space / Прыжок or /fly in Creative mode) ===
            bool isCreative=Game.Session!=null&&Game.Session.Creative;
            if(!isCreative&&CreativeFlyActive){CreativeFlyActive=false;vertical=0f;flyVelocity=Vector3.zero;}
            if(isCreative&&spacePressed)
            {
                float nowTap=Time.unscaledTime;
                if(nowTap-lastSpaceTapUnscaled<=0.34f)
                {
                    ToggleCreativeFlight();
                    lastSpaceTapUnscaled=-10f;
                    Game.Session.Notice=CreativeFlyActive?"🕊 Полёт включён! [Пробел] — вверх · [Ctrl / C] — вниз · [Shift] — ускорение":"Полёт выключен";
                }
                else lastSpaceTapUnscaled=nowTap;
            }
            if(CreativeFlyActive&&isCreative)
            {
                bool flyFast=shiftHeld;
                bool flyUp=spaceHeld;
                bool flyDown=ctrlHeld||cHeld;
                Sprinting=flyFast&&move.sqrMagnitude>0f;
                Crouching=false;
                float horizSpeed=flyFast?18.5f:10.5f;
                float vertSpeed=flyFast?13.5f:8.5f;
                Vector3 wishHoriz=(transform.right*move.x+transform.forward*move.y)*horizSpeed;
                flyVelocity=Vector3.MoveTowards(flyVelocity,wishHoriz,Time.deltaTime*64f);
                float vy=(flyUp?vertSpeed:0f)-(flyDown?vertSpeed:0f);
                Vector3 flyTarget=transform.position+flyVelocity*Time.deltaTime;
                if(!World.Loaded(flyTarget)||!World.Contains(Mathf.FloorToInt(flyTarget.x),1,Mathf.FloorToInt(flyTarget.z)))
                    flyVelocity=Vector3.zero;
                controller.Move((flyVelocity+Vector3.up*vy+impulse)*Time.deltaTime);
                impulse=Vector3.MoveTowards(impulse,Vector3.zero,Time.deltaTime*15f);
                vertical=0f;
                if(flyDown&&controller.isGrounded)
                {
                    CreativeFlyActive=false;
                    flyVelocity=Vector3.zero;
                }
                if(Camera)
                {
                    eyeOffsetCurrent=Mathf.Lerp(eyeOffsetCurrent,PlayerCapsule.EyeHeight,1f-Mathf.Exp(-Time.deltaTime*14f));
                    Camera.transform.localPosition=new Vector3(0f,eyeOffsetCurrent,0f);
                    if(VisualSettings.Current!=null)
                        Camera.fieldOfView=Mathf.Lerp(Camera.fieldOfView,VisualSettings.Current.FieldOfView+(Sprinting?7.5f:0f),1f-Mathf.Exp(-Time.deltaTime*10f));
                }
            }
            else
            {
            // Water is sampled at the eyes and at the waist: an ocean must not count as solid
            // ground, and the player has to be able to float with the head above the surface
            // and hop out onto the shore (player report: "из воды вообще нельзя выйти").
            bool headInWater=World.InFluid(transform.position+Vector3.up*1.5f,7);
            bool bodyInWater=World.InFluid(transform.position+Vector3.up*.55f,7);
            bool swimming=headInWater||bodyInWater;
            if(swimming&&!wasSwimming)GameAudio.PlayLand(6f,true);
            wasSwimming=swimming;
            SwimmingNow=swimming;
            waterExitTimer=Mathf.Max(0f,waterExitTimer-Time.deltaTime);
            Crouching=!swimming&&(cHeld||ctrlHeld);
            Sprinting=Game.Session.Vitals.body.CanSprint&&!swimming&&!Crouching&&shiftHeld&&move.sqrMagnitude>0&&Game.Session&&Game.Session.Vitals.stamina>5;
            float speed=swimming?2.6f:Crouching?2.65f:Sprinting?8:5;
            speed*=Game.Session.Vitals.body.Movement;
            float grav=Mathf.Clamp(GravityScale,.12f,2.0f);

            // Coyote time: keep the grounded window open briefly after walking off an edge,
            // so a jump pressed at the very edge still registers. Jump buffer: remember a
            // jump pressed slightly before landing so it fires on the next ground contact.
            if(controller.isGrounded){coyoteTimer=CoyoteTime;wasGrounded=true;}
            else if(wasGrounded){coyoteTimer-=Time.deltaTime;if(coyoteTimer<=0)wasGrounded=false;}
            if(spacePressed)jumpBufferTimer=JumpBuffer;
            else jumpBufferTimer-=Time.deltaTime;

            float swimBob=0f;
            if(swimming)
            {
                // Buoyancy holds the body at the surface: while the head is submerged the player
                // rises, with the head above water he only treads water slightly below the line,
                // so the old sink/rise oscillation that trapped the player is gone.
                float buoyTarget=headInWater?1.25f:-.30f;
                if(spaceHeld)buoyTarget=3.4f;
                else if(ctrlHeld)buoyTarget=-3.2f;
                vertical=Mathf.MoveTowards(vertical,buoyTarget,Time.deltaTime*(spaceHeld||ctrlHeld?14f:7f));
                // Shore exit: at the surface Space becomes a real jump, high enough to clear a
                // 1–2 block bank instead of being cancelled by the water.
                if(spacePressed&&!headInWater&&!ctrlHeld&&waterExitTimer<=0f)
                {
                    vertical=7.6f*Mathf.Lerp(1f,1.14f,1f-Mathf.Clamp01(grav));
                    waterExitTimer=.55f;
                    jumpBufferTimer=0f;coyoteTimer=0f;wasGrounded=false;jumpCutApplied=true;
                    GameAudio.PlayJump(true);
                }
                if(!spaceHeld&&!ctrlHeld)
                    swimBob=Mathf.Sin(Time.time*2.4f)*.14f;
                if(spaceHeld)speed*=1.18f;
            }
            else
            {
                if(controller.isGrounded&&vertical<0)vertical=-2;
                if(jumpBufferTimer>0&&coyoteTimer>0)
                {
                    vertical=8f*Mathf.Lerp(1f,1.35f,1f-Mathf.Clamp01(grav))*Game.Session.Vitals.body.Movement;
                    jumpBufferTimer=0;coyoteTimer=0;wasGrounded=false;jumpCutApplied=false;
                    GameAudio.PlayJump(false);
                }
                // Variable jump height: releasing space early trims apex while still clearing a 1m voxel block.
                if(vertical>6.95f&&!spaceHeld&&!jumpCutApplied){vertical=Mathf.Max(6.95f,vertical*.86f);jumpCutApplied=true;}
                vertical=Mathf.Max(vertical-22f*grav*Time.deltaTime,-40f*grav);
            }
            Vector3 velocity=(transform.right*move.x+transform.forward*move.y)*speed;
            Vector3 movementTarget=transform.position+velocity*Time.deltaTime;
            if(!World.Loaded(movementTarget)||!World.Contains(Mathf.FloorToInt(movementTarget.x),1,Mathf.FloorToInt(movementTarget.z)))velocity=Vector3.zero;
            if(Crouching&&controller.isGrounded&&!swimming&&velocity.sqrMagnitude>1e-5f)
            {
                Vector3 clampedStep=ClampLedgeStep(transform.position,velocity*Time.deltaTime,0.24f,World.GetBlock);
                velocity=clampedStep/Mathf.Max(1e-5f,Time.deltaTime);
            }
            float impact=vertical;bool groundedBefore=controller.isGrounded;
            Vector3 posBefore=transform.position;
            PlayerCapsule.UpdateStep(controller,velocity);
            // Never let a hit carry the player into a chunk that is not streamed in: that was the
            // path that dropped the player out of the world and teleported him back to spawn.
            if(impulse.sqrMagnitude>.0001f&&
               !World.Loaded(transform.position+new Vector3(impulse.x,0f,impulse.z)*(Time.deltaTime*12f)))impulse=Vector3.zero;
            controller.Move((velocity+Vector3.up*(vertical+swimBob)+impulse)*Time.deltaTime);impulse=Vector3.MoveTowards(impulse,Vector3.zero,Time.deltaTime*22);
            if(!groundedBefore&&controller.isGrounded&&impact<-3.2f)
            {
                landDip=Mathf.Clamp(-impact*0.013f,0.035f,0.17f);
                GameAudio.PlayLand(-impact,swimming);
            }
            // Footstep cadence + subtle eye height & sprint FOV feel
            float horizDist=new Vector2(transform.position.x-posBefore.x,transform.position.z-posBefore.z).magnitude;
            if((controller.isGrounded||swimming)&&horizDist>0.001f)
            {
                stepAccum+=horizDist;
                bobPhase+=horizDist*3.1f;
                float strideLen=swimming?2.1f:Sprinting?2.35f:Crouching?1.45f:1.85f;
                if(stepAccum>=strideLen)
                {
                    stepAccum=0f;
                    ushort below=swimming?(ushort)7:World.GetBlock(Mathf.FloorToInt(transform.position.x),Mathf.FloorToInt(transform.position.y-0.2f),Mathf.FloorToInt(transform.position.z));
                    GameAudio.PlayFootstep(below,Sprinting,Crouching);
                }
            }
            else
            {
                stepAccum=Mathf.Min(stepAccum,1.1f);
            }
            if(Camera)
            {
                landDip=Mathf.MoveTowards(landDip,0f,Time.deltaTime*0.65f);
                float targetEye=Crouching?1.42f:PlayerCapsule.EyeHeight;
                eyeOffsetCurrent=Mathf.Lerp(eyeOffsetCurrent,targetEye,1f-Mathf.Exp(-Time.deltaTime*14f));
                float bobY=controller.isGrounded&&horizDist>0.002f?Mathf.Sin(bobPhase)*(Sprinting?0.028f:Crouching?0.010f:0.019f):0f;
                Camera.transform.localPosition=new Vector3(0f,eyeOffsetCurrent-landDip+bobY,0f);
                if(VisualSettings.Current!=null)
                {
                    float baseFov=VisualSettings.Current.FieldOfView;
                    float wantFov=baseFov+(Sprinting?6.5f:Crouching?-2.0f:0f);
                    Camera.fieldOfView=Mathf.Lerp(Camera.fieldOfView,wantFov,1f-Mathf.Exp(-Time.deltaTime*10f));
                }
            }
            float safeImpact=11f/Mathf.Sqrt(grav);
            if(!groundedBefore&&controller.isGrounded&&impact< -safeImpact&&Game.Session){float hurt=(-impact-safeImpact)*1.5f*grav;Game.Session.DamagePart(hurt,BodyPart.LeftLeg);Game.Session.DamagePart(hurt,BodyPart.RightLeg);}
            }
            if(transform.position.y<1||transform.position.y>250){if(Game.Session)Game.Session.Damage(10000);controller.enabled=false;transform.position=spawn;controller.enabled=true;vertical=0;}
            if(!Game.Session)return;

            if(keyboard!=null)
            {
                var keys=new[]{keyboard.digit1Key,keyboard.digit2Key,keyboard.digit3Key,keyboard.digit4Key,keyboard.digit5Key,keyboard.digit6Key,keyboard.digit7Key,keyboard.digit8Key,keyboard.digit9Key};
                for(int i=0;i<keys.Length;i++)if(keys[i].wasPressedThisFrame)Game.Session.Inventory.selected=i;
                if(mouse!=null){float wheel=mouse.scroll.ReadValue().y;if(wheel>0f)Game.Session.Inventory.selected=(Game.Session.Inventory.selected+1)%Inventory.HotbarCount;else if(wheel<0f)Game.Session.Inventory.selected=(Game.Session.Inventory.selected+Inventory.HotbarCount-1)%Inventory.HotbarCount;}
                if(keyboard.hKey.wasPressedThisFrame){var inv=Game.Session.Inventory;if(inv.Count(Items.Fiber)>=3&&Game.Session.Vitals.Treat()){inv.Remove(Items.Fiber,3);GameAudio.PlayHealOrEat();Game.Session.Notice="Повязка: восстановлено 22 HP";Game.Session.Checkpoint();}else Game.Session.Notice="Для повязки нужны 3 волокна и повреждение";}
                if(keyboard.gKey.wasPressedThisFrame&&!Game.Session.Inventory.ToggleOffhand())Game.Session.Notice="G · выберите факел на хотбаре; для снятия нужно место в сумке";
            }
            if(qPressed){Game.Session.Living.DropActive();}
            if(Game.Session.Living.Pending){Game.Session.ResetMining();return;}
            if(lmbPressed&&Weapons.Has(Game.Session.Inventory.Active.item)&&Game.Session.Inventory.Active.item!=164)
            {
                GameAudio.PlaySwing();
                WorldVisualEffects.TriggerSlash(Camera.transform.position,Camera.transform.rotation,Game.Session.Inventory.Active.item);
            }
            Selected=SurvivalSession.PlaceableBlockForItem(Game.Session.Inventory.Active.item);
            HasTarget=VoxelRaycast.Trace(Camera.transform.position,Camera.transform.forward,6,World.GetBlock,out var target);
            Target=target;
            if(Game.Session.Creative&&HasTarget&&mmbPressed){int id=World.GetBlock(target.Cell.x,target.Cell.y,target.Cell.z);Game.Session.Inventory.slots[Game.Session.Inventory.selected]=new ItemStack{item=id==18?120:id,count=64};Game.Session.Inventory.revision++;}
            if(Game.Session.Inventory.Active.item==164&&!rmbPressed){HasTarget=false;Game.Session.ResetMining();if(lmbPressed)Game.Session.Bow.Fire();return;}
            if(Game.Session.Animals&&Game.Session.Animals.Intersect(new Ray(Camera.transform.position,Camera.transform.forward),HasTarget?target.Distance:6,out var animalId))
            {TargetingAnimal=true;HasTarget=false;Game.Session.ResetMining();if(lmbHeld)Game.Session.Animals.Attack(animalId);return;}
            bool place=rmbPressed;
            if(place)
            {
                Game.Session.ResetMining();
                if(!shiftHeld&&HasTarget)
                {
                    int targetBlock=World.GetBlock(target.Cell.x,target.Cell.y,target.Cell.z);
                    if(targetBlock==BlockRegistry.BedBlockId){Game.UseBed(target.Cell);return;}
                }
                if(Selected==0){Game.Session.UseActive();return;}
                if(!HasTarget||target.Normal==Vector3Int.zero)return;
                var cell=target.Adjacent;
                if(cell.y<=0||!World.Contains(cell.x,cell.y,cell.z)||!World.Loaded((Vector3)cell))return;
                if(!VoxelRaycast.OverlapsPlayer(cell,controller.bounds))Game.Session.Place(cell);
                else Game.Session.Notice="Нельзя поставить блок внутри персонажа";
            }
            else if(lmbHeld&&HasTarget)
            {
                ushort minedId=World.GetBlock(target.Cell.x,target.Cell.y,target.Cell.z);
                if(BlockRegistry.Get(minedId).Hardness>=1.4f)
                {
                    Color sparkCol=minedId==BlockRegistry.CrystalId?new Color(.55f,.88f,1f):new Color(1f,.72f,.26f);
                    WorldVisualEffects.EmitImpactSparks((Vector3)target.Cell+Vector3.one*.5f+(Vector3)target.Normal*.52f,target.Normal,sparkCol,10);
                }
                Game.Session.Mine(target.Cell,Mathf.Min(Time.deltaTime,.25f));
            }
            else Game.Session.ResetMining();

            var vfx=WorldVisualEffects.Ensure(Game.transform);
            if(vfx&&Camera)
            {
                vfx.TrackedCamera=Camera.transform;

                vfx.DayClock01=Game.Session.Data!=null?(float)(Game.Session.Data.clock%1.0):0.5f;
                int actIt=Game.Session.Inventory.Active.count>0?Game.Session.Inventory.Active.item:0;
                bool hasOffhand=Game.Session.Inventory.offhand!=null&&Game.Session.Inventory.offhand.count>0;
                vfx.HoldingTorch=hasOffhand||actIt==Items.Torch||actIt==BlockRegistry.TorchBlockId;
            }
        }
    }
}
