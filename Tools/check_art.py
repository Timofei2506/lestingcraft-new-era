from pathlib import Path
from PIL import Image
import numpy as np,json
root=Path(__file__).resolve().parents[1];folder=root/'Assets/Art/PBR'
info=json.loads((folder/'materials.json').read_text())
for layer in info['layers']:
 for suffix in ('albedo','normal','mask'):
  path=folder/f'{layer}_{suffix}.jpg';im=Image.open(path if path.exists() else path.with_suffix('.png'));im=im.convert('RGBA' if suffix=='mask' else 'RGB');assert im.size in ((512,512),(1024,1024))
  a=np.asarray(im)
  if suffix=='albedo':
   assert np.abs(a[0].astype(float)-a[-1]).mean()<3 if path.exists() else np.abs(a[0].astype(float)-a[-1]).max()<=1
   assert np.abs(a[:,0].astype(float)-a[:,-1]).mean()<3 if path.exists() else np.abs(a[:,0].astype(float)-a[:,-1]).max()<=1
  if suffix=='normal':
   assert a[:,:,2].min()>180
  if suffix=='mask':assert a.shape[-1]==4
for name in ('PrototypeGame','FirstPersonController'):
 assert 'OnGUI(' not in (root/f'Assets/Scripts/Runtime/{name}.cs').read_text()
assert 'defaultRenderPipeline=null' not in (root/'Assets/Scripts/Runtime/PrototypeGame.cs').read_text()
print('PASS:',len(info['layers']),'material sets, dimensions, periodic albedo seams, normals/masks, no legacy IMGUI/pipeline shutdown')


# ---------------------------------------------------------------------------


# ---------------------------------------------------------------------------
# Ground-level motes: the ambient particle layer is driven by the engine-free MoteField table.
# The single earth world resolves one profile from precipitation/wind/glow/shelter; submerged
# and sheltered states fall back to the explicit inert profile.
# ---------------------------------------------------------------------------
import re as _re
motes = (root / 'Assets/Scripts/Presentation/MoteField.cs').read_text()
weather = (root / 'Assets/Scripts/Presentation/DynamicWeather.cs').read_text()
assert 'public enum MoteKind' in motes, 'MoteField must expose the mote vocabulary'
assert 'public static MoteProfile Resolve(' in motes, 'MoteField must resolve the earth profile'
assert 'MoteField.Resolve(' in weather, 'DynamicWeather must drive motes from MoteField.Resolve'
assert 'MoteField.NoneProfile' in weather, 'submerged/sheltered states must use the explicit inert profile'
assert 'MoteField.MaxParticles(' in weather, 'the particle budget must come from the table'
kinds = _re.findall(r'^\s{8}([A-Z][A-Za-z]+) = (\d+),', motes, _re.M)
assert len(kinds) >= 10, f'expected the full mote vocabulary, found {len(kinds)}'
assert len(set(k for k, _ in kinds)) == len(kinds), 'duplicate mote kind names'
assert 'Generated/Motes' in weather, 'motes must load the generated Motes material'
build = (root / 'Assets/Editor/PresentationAssets.cs').read_text()
assert 'ParticleMaterial("Motes", true)' in build, 'PresentationAssets must generate the Motes material'
assert 'ParticleMaterial("Precipitation", false)' in build and 'ParticleMaterial("Fire", true)' in build, 'existing particle materials must stay generated'
print('PASS ground motes:', len(kinds), 'kinds, table-driven driver, generated material')


# ---------------------------------------------------------------------------
# Storm gleam on water: the water shader still consumes the strike envelope, but the single
# earth world has no lightning realms, so DynamicWeather publishes a zero packet. The shader
# contract stays asserted so the packet cannot silently stop being declared/used.
# ---------------------------------------------------------------------------
water = (root / 'Assets/Resources/Water.shader').read_text()
assert 'float2 _LCStormGleam;' in water, 'Water.shader must declare the strike gleam packet'
assert water.count('_LCStormGleam') >= 2, 'Water.shader must use the strike gleam, not just declare it'
assert 'strike=' in water.replace(' ', '') and 'foam=saturate(foam+strike' in water.replace(' ', ''), \
    'the gleam must reach both the colour and the foam line'
assert 'top*sky' in water.replace(' ', ''), 'the gleam must stay off vertical water faces'
assert 'Shader.SetGlobalVector("_LCStormGleam",Vector4.zero)' in weather, 'earth weather must publish an inert gleam packet'
print('PASS storm gleam: shader packet contract intact, earth driver publishes zero')


# ---------------------------------------------------------------------------
# Precipitation looks: WeatherSample only knows rain/snow/storm; the engine-free table decides
# tint, size, length, speed and visibility for the earth rain/snow pair.
# ---------------------------------------------------------------------------
precip = (root / 'Assets/Scripts/Presentation/PrecipitationLook.cs').read_text()
assert 'public enum PrecipitationStyle' in precip, 'PrecipitationLook must expose the style vocabulary'
for token in ('PrecipitationLooks.Resolve(', 'PrecipitationLooks.Visible('):
    assert token in weather, f'DynamicWeather must use {token}'
assert 'look.R' in weather and 'look.Length' in weather and 'look.Fall' in weather, \
    'tint, streak length and fall speed must all come from the look table'
assert 'shows?Mathf.Max(0f,effPrecip-effSnow)*1400:0f' in weather, \
    'precipitation emission must be gated by PrecipitationLooks.Visible'
styles = _re.findall(r'^\s{8}([A-Z][A-Za-z]+) = (\d+),', precip, _re.M)
assert len(styles) >= 6, f'expected the full precipitation vocabulary, found {len(styles)}'
print('PASS precipitation looks:', len(styles), 'styles, driver takes look + visibility from the table')
