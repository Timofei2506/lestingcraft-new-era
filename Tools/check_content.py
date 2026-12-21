from model_io import load_catalog,save_catalog
"""Cross-check the shipped catalog, generated models/icons, maps and AI masters without Unity."""
from pathlib import Path
import json,re
from PIL import Image
R=Path(__file__).resolve().parents[1]
blocks=json.loads((R/'Assets/Resources/Models/ExpandedBlocks.json').read_text())['blocks']
names=re.findall(r'"([a-z0-9-]+)"',(R/'Assets/Scripts/Presentation/SurfaceLayers.cs').read_text().split('Names={')[1].split('};')[0])
assert len(names)==109 and len(set(names))==len(names), f'expected 109 surface layers, got {len(names)}'
rows=re.findall(r'new ExpandedBlock\((\d+),"([^"]+)","([^"]+)",([\d.]+)f,(true|false),(\d+)\)',(R/'Assets/Scripts/Gameplay/ExpandedContent.cs').read_text())
assert len(rows)==65, f'expected 65 expanded block rows, got {len(rows)}'
assert [b['id'] for b in blocks]==[int(r[0]) for r in rows]
for b,row in zip(blocks,rows):
 id,name,surface,hardness,pick,layer=row
 assert int(id)==b['id'] and name==b['name'] and surface==b['surface']
 assert float(hardness)==b['hardness'] and (pick=='true')==b['pick'] and names[int(layer)]==surface
catalog=load_catalog(R)
row_ids={int(r[0]) for r in rows}
expected=set(range(1,18))|row_ids|set(range(100,109))|set(range(110,115))|set(range(120,124))|set(range(130,133))|{135,136,138,139,140,141,142,143,144,145,146,147,148}|set(range(149,166))|set(range(190,197))|{666}
assert len(expected)==141 and {m['id'] for m in catalog['models']}==expected, f"catalog models {len(catalog['models'])} != expected {len(expected)}"
assert len(catalog['colors'])==len(catalog['layers']) and all(0<=x<len(names) for x in catalog['layers'])
for m in catalog['models']:
 assert len(m['cells'])%4==0 and len(m['cells'])>(400 if m['id']==165 else 900)
 assert all(0<=p<len(catalog['colors']) for p in m['cells'][3::4])
 image=Image.open(R/f'Assets/Resources/VoxelIcons/Item{m["id"]}.png').convert('RGBA')
 assert image.size==(384,384) and image.getchannel('A').getextrema()[1]>0
 if m['id'] in [11,44]:assert image.getchannel('A').getextrema()[1]<255
masters=list((R/'ArtSource/Textures/Iteration11').glob('*.jpg'))
if not masters: masters=list((R/'ArtSource/_Archive/Iteration11').glob('*.jpg'))
assert len(masters)==9
for p in masters:
 image=Image.open(p);assert min(image.size)>=512
animal_info=json.loads((R/'Assets/Art/PBR/materials.json').read_text())['animalTextures']
assert len(animal_info['species'])==30 and {'deer-fur','hare-fur','boar-bristles','wolf-fur','bear-fur','fox-fur','bison-fur','goat-fur','lynx-fur','beaver-fur','frog-skin','eagle-feathers','owl-feathers','penguin-plumage','camel-coat','scorpion-chitin','turtle-shell','moose-fur','capybara-fur','voidray-skin','ash-hound-hide','cherenkov-leech-skin','rad-scorpion-carapace','mutant-boar-hide','slag-carapace','fallout-crow-plumage','gamma-ray-membrane','bone-stalker-hide','vitrified-golem-crust','wraith-shroud'}==set(animal_info['species'].values())
import hashlib
for item in animal_info['masters']:
 p=R/item['path'];assert hashlib.sha256(p.read_bytes()).hexdigest()==item['sha256']
 assert min(Image.open(p).size)>=512
assert len(animal_info['masters'])==3
visual=(R/'Assets/Scripts/Presentation/AnimalVisual.cs').read_text()
assert re.search(r'fur\s*=\s*FurLayerForSpecies\(kind\)', visual) and 'if(fur<0)fur=4' not in visual
assert '_Tint'  in (R/'Assets/Resources/CrystalGlass.shader').read_text()
assert 'Items.CatalogIds' in (R/'Assets/Editor/PresentationAssets.cs').read_text(), "editor icon bake must iterate the live item catalog"
print(f'PASS: {len(blocks)} expanded blocks / {len(rows)} registry rows, {len(names)} surface layers, {len(catalog["models"])} shared voxel models and 384px transparent icons, 30 species PBR coats; no missing resource assets')
