using System;
using LestingCraft.Presentation;
// MoteField is the ground-level ambient particle table: engine-free, so the single earth
// world's pollen profile, its weather damping and its shelter recovery are verifiable
// without a renderer.
static class CheckMoteField {
 static int n=0;
 static void A(bool c,string m){n++; if(!c) throw new Exception("FAIL: "+m);}
 static bool In(float v,float lo,float hi){return v>=lo&&v<=hi;}
 static int Main(){
  var p=MoteField.For();
  A(Enum.IsDefined(typeof(MoteKind),p.Kind),"defined mote kind");
  A(p.Active&&p.Kind==MoteKind.Pollen,"earth profile is active pollen");
  A(In(p.Rate,.5f,60f),"rate sane: "+p.Rate);
  A(In(p.SizeMin,.002f,.12f)&&p.SizeMax>=p.SizeMin&&p.SizeMax<=.16f,"sizes sane");
  A(In(p.Vertical,-3f,3f),"vertical drift sane");
  A(In(p.Lateral,-3f,3f),"lateral drift sane");
  A(In(p.Box,6f,30f),"spawn box sane");
  A(In(p.R,.05f,1f)&&In(p.G,.05f,1f)&&In(p.B,.05f,1f),"colour channels sane");
  A(In(p.Alpha,.1f,1f),"alpha sane");
  // Motes must actually move: a still mote is a stuck sprite.
  A(Math.Abs(p.Vertical)>0.05f||Math.Abs(p.Lateral)>0.05f,"motes drift");
  int cap=MoteField.MaxParticles(p);
  A(cap>=8&&cap<=400,"particle budget bounded: "+cap);

  // The explicit inert profile never emits, whatever the weather.
  A(!MoteField.NoneProfile.Active&&MoteField.NoneProfile.Kind==MoteKind.None,"inert profile has kind None");
  A(MoteField.MaxParticles(MoteField.NoneProfile)==0,"inert profile has zero particle budget");

  // Weather damping: a downpour hides the motes, a drizzle does not.
  float calm=MoteField.Resolve(0f,0f,0f,false).Rate;
  float damp=MoteField.Resolve(.5f,0f,0f,false).Rate;
  float stormy=MoteField.Resolve(1f,0f,0f,false).Rate;
  A(Math.Abs(calm-p.Rate)<1e-4f,"calm weather keeps full rate");
  A(damp<calm&&damp>0f,"drizzle thins motes but does not erase them");
  A(stormy<damp,"downpour thins them further");
  A(stormy>calm*.15f,"even in a storm some motes survive");
  // Sheltering under a roof restores some of them.
  A(MoteField.Resolve(1f,0f,0f,true).Rate>stormy,"shelter restores motes in a storm");

  // Wind pushes drift laterally, in the direction the mote already tends towards.
  var calmDrift=MoteField.Resolve(0f,0f,0f,false).Lateral;
  var windyDrift=MoteField.Resolve(0f,1f,0f,false).Lateral;
  A(windyDrift>calmDrift,"wind stretches lateral drift");

  // The earth profile does not follow the glow channel: noon and night agree.
  var noon=MoteField.Resolve(0f,0f,0f,false);
  var night=MoteField.Resolve(0f,0f,1f,false);
  A(noon.Alpha==night.Alpha&&noon.Rate==night.Rate,"glow does not affect the earth profile");

  // Out-of-range inputs must clamp, not explode.
  var clamped=MoteField.Resolve(5f,-3f,9f,false);
  A(In(clamped.Rate,0f,60f)&&In(clamped.Lateral,-3.1f,3.1f)&&In(clamped.Alpha,0f,1f),"inputs clamp safely");

  Console.WriteLine("PASS: "+n+" mote-field assertions for the single earth profile.");
  return 0;
 }
}
