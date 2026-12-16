// Run from any working directory: node tools/sync-unity-fixtures.mjs
import {readFileSync,writeFileSync,mkdirSync,existsSync} from 'node:fs';
const cells=zone=>zone.map(([row,column])=>({row,column}));
const mirror=levels=>levels.map(({goal,expectedSolution,rivalEvents,...l})=>({
  ...l,goals:Object.entries(goal).map(([item,count])=>({item,count})),
  rivalEvents:rivalEvents.map(({zone,altZone,legacyZone,previousZone,...e})=>({
    ...e,zone:cells(zone),...(altZone?{altZone:cells(altZone)}:{}),...(legacyZone?{legacyZone:cells(legacyZone)}:{}),
    ...(previousZone?{previousZone:cells(previousZone)}:{})
  })),
  expectedSolution:expectedSolution.map(([r1,c1,r2,c2])=>({r1,c1,r2,c2}))
}));
const f=JSON.parse(readFileSync(new URL('../levels/prototype_levels.json',import.meta.url),'utf8'));
const catalog={schemaVersion:1,levels:mirror(f.levels)};
const url=new URL('../unity/Assets/Resources/',import.meta.url);
mkdirSync(url,{recursive:true});
writeFileSync(new URL('PrototypeLevels.json',url),JSON.stringify(catalog,null,2)+'\n');
// Experimental packs (schema 2): composed at runtime by progression ids, never merged into the catalog above.
for(const [src,dst] of [['time_rival_levels.json','TimeRivalLevels.json'],['flash_sale_levels.json','FlashSaleLevels.json']]){
  const packUrl=new URL('../levels/'+src,import.meta.url);
  if(!existsSync(packUrl))continue;
  const p=JSON.parse(readFileSync(packUrl,'utf8'));
  writeFileSync(new URL(dst,url),JSON.stringify({schemaVersion:p.schemaVersion,progression:p.progression,levels:mirror(p.levels)},null,2)+'\n');
}
// Generator V5 production progression (default run, ĐỀ XUẤT 16/12/2026): levels in progression order plus a "meta"
// array (display level, planned/measured class, intent, scores) read by analytics and the Level Tool, never by rules.
{
  const prodUrl=new URL('../levels/production_v5_levels.json',import.meta.url);
  if(existsSync(prodUrl)){
    const p=JSON.parse(readFileSync(prodUrl,'utf8'));
    const byId=new Map(p.levels.map(l=>[l.id,l]));
    const ordered=p.progression.map(id=>byId.get(id));
    const meta=ordered.map(l=>({id:l.id,display:l.v5.display,target:l.v5.target,measured:l.v5.measured,intent:l.v5.intent,arc:l.v5.arc,
      confidence:l.v5.confidence,difficulty:l.v5.difficulty,quality:l.v5.quality,tension:l.v5.tension}));
    const levels=mirror(ordered.map(({v5,...l})=>l));   // verification kept, as in the pack mirrors
    writeFileSync(new URL('ProductionLevels.json',url),JSON.stringify({schemaVersion:p.schemaVersion,catalogVersion:p.catalogVersion,progression:p.progression,levels,meta},null,2)+'\n');
  }
}
