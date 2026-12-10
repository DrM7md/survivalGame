using System;
using System.IO;
using System.Linq;
using Wildhaven;
using Wildhaven.Localization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

int checks=0;
void Check(bool condition,string description){if(!condition)throw new Exception(description);checks++;Console.WriteLine("PASS "+description);}
var rules=new SurvivalRules(new SaveData{wood=30,stone=20});
Check(!rules.TryBuild(Tool.Roof)&&rules.Wood==30,"Roof before foundation is rejected without consuming wood");
for(int i=0;i<6;i++)Check(rules.TryBuild(rules.RequiredPiece),"Build shelter piece "+(i+1));
Check(rules.Pieces==6&&rules.Wood==16&&!rules.TryBuild(Tool.Wall),"Complete shelter costs 14 wood and rejects extra pieces");
Check(rules.TryFire(4,3)&&rules.Wood==12&&rules.Stone==18,"Campfire spends the right resources");
for(int i=0;i<600;i++)rules.Tick(.25f,false,true,true);
Check(rules.Won&&rules.Day>=2,"Complete shelter and fire unlock survival objective on day two");
var empty=new SurvivalRules(new SaveData{wood=0,stone=0,berries=0});
Check(!empty.TryBuild(Tool.Floor)&&!empty.TryFire(3,3)&&!empty.TryEat(),"Insufficient resources reject build, fire, and eating");
Check(empty.TryHarvest(ResourceKind.Wood)&&empty.Wood==3&&empty.TotalWood==3,"Wood harvest yields resources and tracks the quest");
Check(empty.TryBuild(Tool.Floor)&&empty.Wood==0,"Harvested resources can be spent on a foundation");
Check(empty.TryHarvest(ResourceKind.Stone)&&empty.Stone==2,"Stone harvest yield");
Check(empty.TryHarvest(ResourceKind.Berries)&&empty.Berries==2,"Berry harvest yield");
Check(empty.TryEat()&&empty.Berries==1&&empty.Hunger==100,"Eating consumes one berry and clamps hunger");
Check(!empty.TryEat()&&empty.Berries==1,"Full hunger does not waste food");
var starve=new SurvivalRules(new SaveData{health=1,hunger=0,minutes=1200});
starve.Tick(.25f,false,false,false);starve.Tick(.25f,false,false,false);
Check(starve.Dead&&!starve.TryHarvest(ResourceKind.Wood)&&!starve.TryEat(),"Hunger and night exposure cause death and block actions");
var outside=new SurvivalRules(new SaveData{minutes=1200,health=50});outside.Tick(.25f,false,false,false);
var inside=new SurvivalRules(new SaveData{minutes=1200,health=50});inside.Tick(.25f,false,false,true);
Check(outside.Health<inside.Health&&inside.Health==50,"Shelter protects from night exposure");
inside.Tick(.25f,false,true,false);Check(inside.Health>50,"Fire heals a fed survivor");
var tired=new SurvivalRules(new SaveData{stamina=3});Check(!tired.TryHarvest(ResourceKind.Wood),"Exhausted survivor cannot harvest");
tired.Tick(.25f,false,false,false);tired.Tick(.25f,false,false,false);Check(tired.TryHarvest(ResourceKind.Wood),"Rest restores stamina for harvesting");
var sanitized=new SurvivalRules(new SaveData{pieces=90,wood=-8,health=float.NaN,hunger=float.PositiveInfinity,x=float.NaN,minutes=-1});
Check(sanitized.Pieces==6&&sanitized.Wood==0&&sanitized.Health==100&&sanitized.Hunger==85&&sanitized.Minutes==0,"Invalid numeric save data is sanitized");
// ---------- The island ----------
Check(IslandShape.Height(IslandShape.SpawnX,IslandShape.SpawnZ)>0.3f&&IslandShape.BiomeAt(IslandShape.SpawnX,IslandShape.SpawnZ)==Biome.Beach,"A new journey starts on a dry beach");
Check(IslandShape.CanStand(IslandShape.SpawnX,IslandShape.SpawnZ)&&IslandShape.CanStand(IslandShape.CampX,IslandShape.CampZ),"Spawn and camp are standable");
Check(MathF.Abs(IslandShape.Height(IslandShape.CampX+3,IslandShape.CampZ-3)-IslandShape.CampHeight)<0.01f&&IslandShape.CampHeight>1.7f,"The camp plot is level and above the beach");
{bool ringed=true;for(int i=-190;i<=190;i+=5)ringed&=IslandShape.Height(i,-190)<0&&IslandShape.Height(i,190)<0&&IslandShape.Height(-190,i)<0&&IslandShape.Height(190,i)<0;Check(ringed,"The sea surrounds the island on every side");}
Check(!IslandShape.CanStand(0,-191)&&!IslandShape.CanStand(500,0),"Deep water and the world edge cannot be walked on");
{float highest=0;int land=0,total=0;for(int x=-190;x<=190;x+=4)for(int z=-190;z<=190;z+=4){float h=IslandShape.Height(x,z);highest=MathF.Max(highest,h);total++;if(h>0)land++;}
Check(highest>35&&highest<80,"The mountain rises well above the hills ("+highest+" m)");Check(land>total/5&&land<total*3/5,"Land covers a sensible share of the map ("+land*100/total+"%)");}
Check(IslandShape.Height(12.5f,-40.25f)==IslandShape.Height(12.5f,-40.25f)&&Noise.Value(3.7f,9.1f,5)>=0&&Noise.Value(3.7f,9.1f,5)<=1,"Terrain noise is repeatable and bounded");
Check(sanitized.Capture(1,2,3).version==1,"Save schema is explicitly versioned");
bool rejected=false;try{new SurvivalRules(new SaveData{version=99});}catch(ArgumentException){rejected=true;}Check(rejected,"Unknown save versions are rejected");
var limits=new SurvivalRules(new SaveData{wood=100,stone=100});for(int i=0;i<6;i++)Check(limits.TryFire(i*3,4),"Create permitted campfire "+(i+1));
Check(!limits.TryFire(30,4),"Campfire count is bounded");
Check(!limits.TryFire(float.NaN,0),"Invalid campfire coordinates are rejected");
var persisted=new SaveData();var first=new SurvivalRules(persisted);for(int i=0;i<5;i++)first.RecordHit(42);
first.Capture(12,9,40);var json=System.Text.Json.JsonSerializer.Serialize(persisted,new System.Text.Json.JsonSerializerOptions{IncludeFields=true});
var restored=new SurvivalRules(System.Text.Json.JsonSerializer.Deserialize<SaveData>(json,new System.Text.Json.JsonSerializerOptions{IncludeFields=true})!);
Check(restored.Hits(42)==5&&restored.Capture(12,9,40).x==12,"State DTO preserves depleted resources across serialization");
var fresh=new SurvivalRules(new SaveData());Check(fresh.Hits(42)==0&&fresh.Pieces==0&&!fresh.Won,"New journey starts clean");
void Shapes(string input,string expected,string description){Check(ArabicShaper.Shape(input)==expected,description);}
Shapes("مغامرة","ﻣﻐﺎﻣﺮﺓ","Arabic shaping joins letters by position");
Shapes("الأول","ﺍﻷﻭﻝ","Arabic shaping forms the lam-alef ligature");
Shapes("حرّك","ﺣﺮّﻙ","Arabic shaping keeps marks after their letter");
Shapes("WASD","DSAW","Latin words are pre-reversed for mirroring");
Shapes("85/100","001/58","Numbers with a separator stay one run");
Shapes("Shift 5","5 tfihS","Digits after a Latin word join its run");
Shapes("1  ·  08:00","1  ·  00:80","Separate numbers are reversed independently");
Shapes("+3 خ","3+ ﺥ","A sign stays in front of its number");
Shapes("AB\nCD","BA\nDC","Each line is prepared on its own");
string root=args.Length>0?args[0]:Path.GetFullPath("..");
foreach(string file in Directory.GetFiles(Path.Combine(root,"Assets"),"*.cs",SearchOption.AllDirectories))
{
    var tree=CSharpSyntaxTree.ParseText(File.ReadAllText(file),new CSharpParseOptions(LanguageVersion.CSharp9));
    var errors=tree.GetDiagnostics().Where(d=>d.Severity==DiagnosticSeverity.Error).ToArray();
    Check(errors.Length==0,"C# syntax: "+Path.GetFileName(file)+" "+string.Join(";",errors.Select(e=>e.ToString())));
}
Console.WriteLine($"{checks} checks passed. Rules compiled on .NET 8; Unity APIs, shader, input, scene, and device builds require Unity Editor validation.");
