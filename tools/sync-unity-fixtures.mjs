// Run from any working directory: node tools/sync-unity-fixtures.mjs
import {readFileSync,writeFileSync,mkdirSync,existsSync} from 'node:fs';
const mirror=levels=>levels.map(({goal,expectedSolution,rivalEvents,...l})=>({...l,goals:Object.entries(goal).map(([item,count])=>({item,count})),rivalEvents:rivalEvents.map(({zone,...e})=>({...e,zone:zone.map(([row,column])=>({row,column}))})),expectedSolution:expectedSolution.map(([r1,c1,r2,c2])=>({r1,c1,r2,c2}))}));
const f=JSON.parse(readFileSync(new URL('../levels/prototype_levels.json',import.meta.url),'utf8'));
const catalog={schemaVersion:1,levels:mirror(f.levels)};
const url=new URL('../unity/Assets/Resources/',import.meta.url);
mkdirSync(url,{recursive:true});
writeFileSync(new URL('PrototypeLevels.json',url),JSON.stringify(catalog,null,2)+'\n');
// Experimental timed-rival pack (schema 2): composed at runtime by progression ids, never merged into the catalog above.
const packUrl=new URL('../levels/time_rival_levels.json',import.meta.url);
if(existsSync(packUrl)){
  const p=JSON.parse(readFileSync(packUrl,'utf8'));
  writeFileSync(new URL('TimeRivalLevels.json',url),JSON.stringify({schemaVersion:p.schemaVersion,progression:p.progression,levels:mirror(p.levels)},null,2)+'\n');
}
