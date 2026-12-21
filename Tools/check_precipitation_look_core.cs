using System;
using LestingCraft.Presentation;
// Precipitation looks: the earth rain/snow pair, their derived tint/speed relationships and
// the visibility gate the driver uses.
static class CheckPrecipitationLook {
 static int n=0;
 static void A(bool c,string m){n++; if(!c) throw new Exception("FAIL: "+m);}
 static bool In(float v,float lo,float hi){return v>=lo&&v<=hi;}
 static int Main(){
  var rain=PrecipitationLooks.Rain();
  var snow=PrecipitationLooks.Resolve(true);
  var rainy=PrecipitationLooks.Resolve(false);
  foreach(var look in new[]{rain,snow}){
   A(Enum.IsDefined(typeof(PrecipitationStyle),look.Style),"defined style");
   A(In(look.Length,.3f,2f),"length sane");
   A(In(look.Fall,.2f,1.5f),"fall speed sane");
   A(In(look.Size,.5f,1.4f),"size sane");
   A(In(look.R,0f,1f)&&In(look.G,0f,1f)&&In(look.B,0f,1f),"tint sane");
   A(In(look.Alpha,.2f,.8f),"opacity sane");
   A(look.Billboard==look.Flakes,"renderer mode derived once");
  }
  A(rain.Style==PrecipitationStyle.WaterRain&&!rain.Flakes,"earth rain streaks as water");
  A(rainy.Style==rain.Style&&rainy.Fall==rain.Fall&&rainy.Length==rain.Length,"rain path untouched by Resolve");
  // Snow resolution: always flakes, always lighter tint, never the rain speed.
  A(snow.Style==PrecipitationStyle.Snow&&snow.Flakes,"snow tumbles like flakes");
  A(snow.Fall<rain.Fall,"snow falls slower than rain");
  A(snow.Length<rain.Length||snow.Size>rain.Size,"snow reads as flakes, not streaks");
  A(snow.Alpha>rain.Alpha,"snow is more opaque than rain");
  A(snow.R>=rain.R&&snow.G>=rain.G&&snow.B>=rain.B,"snow tint is lifted toward white");
  // Visibility gate.
  A(!PrecipitationLooks.Visible(0f),"zero precipitation is invisible");
  A(!PrecipitationLooks.Visible(.01f),"threshold precipitation is invisible");
  A(PrecipitationLooks.Visible(.02f)&&PrecipitationLooks.Visible(1f),"real precipitation shows");

  Console.WriteLine("PASS: "+n+" precipitation-look assertions for earth rain/snow.");
  return 0;
 }
}
