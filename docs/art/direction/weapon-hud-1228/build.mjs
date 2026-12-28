// Run from the project root. Bundle the captured HUD for offline comparison.
import {readFileSync, mkdirSync, writeFileSync} from 'node:fs';
const source = name => readFileSync(new URL(name, import.meta.url));
const skills = ['sword','shortbow','firestaff','relic'].map(id => {
  const {name, skill} = JSON.parse(readFileSync('Assets/Game/03.Resources/Resources/Data/Item/' + id + '.json'));
  return {weapon:name, name:skill.name, seconds:skill.cooldown};
});
const out = 'output/direction/weapon-hud-1228';
mkdirSync(out, {recursive:true});
writeFileSync(out+'/index.html',source('view.html.in').toString()
  .replace('src="hud.png"', 'src="data:image/png;base64,'+source('hud.png').toString('base64')+'"')
  .replace('/*SKILLS*/null',JSON.stringify(skills)));
