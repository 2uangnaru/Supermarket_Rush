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
// Generator V5 production progressions: levels in progression order plus a "meta"
// array (display level, planned/measured class, intent, scores) read by analytics and the Level Tool, never by rules.
// Keep an authored presentation class when present; legacy production entries use their measured V5 class.
// The original measured result remains in the meta array independently of the authored class.
const v5Mirror=p=>{
  const byId=new Map(p.levels.map(l=>[l.id,l]));
  const ordered=p.progression.map(id=>byId.get(id));
  const meta=ordered.map(l=>({id:l.id,display:l.v5.display,target:l.v5.target,measured:l.v5.measured,intent:l.v5.intent,arc:l.v5.arc,
    confidence:l.v5.confidence,difficulty:l.v5.difficulty,quality:l.v5.quality,tension:l.v5.tension}));
  const levels=mirror(ordered.map(({v5,difficultyClass,...l})=>({...l,difficultyClass:difficultyClass??v5.measured})));
  return JSON.stringify({schemaVersion:p.schemaVersion,catalogVersion:p.catalogVersion,progression:p.progression,levels,meta},null,2)+'\n';
};
// Default run = the 30-level journey (ĐỀ XUẤT 23/12/2026). The earlier default (V5.0, 20 levels) stays playable from the
// Playtest Catalog menu as ProductionV50Levels.json and keeps all of its checks.
for(const [src,dst] of [['production_journey_levels.json','ProductionLevels.json'],['production_v5_levels.json','ProductionV50Levels.json']]){
  const prodUrl=new URL('../levels/'+src,import.meta.url);
  if(existsSync(prodUrl))writeFileSync(new URL(dst,url),v5Mirror(JSON.parse(readFileSync(prodUrl,'utf8'))));
}
// Levels 31-50 that continue the default run (Item Director test batch, ĐỀ XUẤT 23/12/2026): a fixture, not in the run.
{
  const u=new URL('../levels/journey_31_50_experimental.json',import.meta.url),fx=new URL('../tests/fixtures/v5_3/',import.meta.url);
  if(existsSync(u)){mkdirSync(fx,{recursive:true});writeFileSync(new URL('Journey31to50.json',fx),v5Mirror(JSON.parse(readFileSync(u,'utf8'))));}
}
// Generator V5.1 candidate catalogs (ĐỀ XUẤT, not the default run): mirrored as test fixtures only, never into Resources.
{
  const fx=new URL('../tests/fixtures/v5_1/',import.meta.url);
  for(const [src,dst] of [['production_v5_1_balanced.json','ProductionV51Balanced.json'],['v5_1_scale_21_50_experimental.json','ScaleV51.json']]){
    const u=new URL('../levels/'+src,import.meta.url);
    if(!existsSync(u))continue;
    mkdirSync(fx,{recursive:true});
    writeFileSync(new URL(dst,fx),v5Mirror(JSON.parse(readFileSync(u,'utf8'))));
  }
}
// Generator V5.2 candidate (ĐỀ XUẤT, not the default run): fixtures for the checks, and the Balanced candidate also as
// Resources/CandidateBalancedLevels.json so the owner can pick it in Unity (Supermarket Rush > Playtest Catalog) with its
// own save slot. ProductionLevels.json is never replaced by a candidate.
{
  const fx=new URL('../tests/fixtures/v5_2/',import.meta.url);
  for(const [src,dst,resource] of [['production_v5_2_balanced.json','BalancedV52.json','CandidateBalancedLevels.json'],['v5_2_scale_21_50_experimental.json','ScaleV52.json',null]]){
    const u=new URL('../levels/'+src,import.meta.url);
    if(!existsSync(u))continue;
    mkdirSync(fx,{recursive:true});
    const text=v5Mirror(JSON.parse(readFileSync(u,'utf8')));
    writeFileSync(new URL(dst,fx),text);
    if(resource)writeFileSync(new URL(resource,url),text);
  }
}
