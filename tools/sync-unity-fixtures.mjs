// Run from any working directory: node tools/sync-unity-fixtures.mjs
import {readFileSync,writeFileSync,mkdirSync} from 'node:fs';
const f=JSON.parse(readFileSync(new URL('../levels/prototype_levels.json',import.meta.url),'utf8'));
const catalog={schemaVersion:1,levels:f.levels.map(({goal,expectedSolution,rivalEvents,...l})=>({...l,goals:Object.entries(goal).map(([item,count])=>({item,count})),rivalEvents:rivalEvents.map(({zone,...e})=>({...e,zone:zone.map(([row,column])=>({row,column}))})),expectedSolution:expectedSolution.map(([r1,c1,r2,c2])=>({r1,c1,r2,c2}))}))};
const url=new URL('../unity/Assets/Resources/',import.meta.url);
mkdirSync(url,{recursive:true});
writeFileSync(new URL('PrototypeLevels.json',url),JSON.stringify(catalog,null,2)+'\n');
