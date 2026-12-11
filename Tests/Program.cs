using System;
using System.IO;
using System.Linq;
using Wildhaven;
using Wildhaven.Localization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

int checks=0;
void Check(bool condition,string description){if(!condition)throw new Exception(description);checks++;Console.WriteLine("PASS "+description);}
SaveData Blank(){return new SaveData{items=new System.Collections.Generic.List<ItemRecord>()};}
SaveData With(params (Item item,int count)[] items){var data=Blank();foreach(var entry in items)data.items.Add(new ItemRecord{item=(int)entry.item,count=entry.count});return data;}
SaveData Rich(){return With((Item.Wood,40),(Item.Sticks,40),(Item.Stone,30),(Item.Fibre,40),(Item.Leaves,40),(Item.Rope,20));}
float campX=IslandShape.CampX,campZ=IslandShape.CampZ,campY=IslandShape.CampHeight;
// Aims straight down at a spot on the ground, standing right next to it.
BuildAim Down(float x,float z,float yaw=0,int turns=0){return new BuildAim{X=x,Y=IslandShape.Height(x,z),Z=z,DirectionY=-1,Yaw=yaw,Turns=turns,BuilderX=x,BuilderZ=z-1};}
BuildAim At(float x,float y,float z,float dx,float dy,float dz){float l=MathF.Sqrt(dx*dx+dy*dy+dz*dz);return new BuildAim{X=x,Y=y,Z=z,DirectionX=dx/l,DirectionY=dy/l,DirectionZ=dz/l,BuilderX=x,BuilderZ=z};}
bool Near(float a,float b){return MathF.Abs(a-b)<.01f;}

// ---------- Items and gathering ----------
var gatherer=new SurvivalRules(Blank());var gained=new System.Collections.Generic.List<ItemAmount>();
Check(gatherer.TryHarvest(1,NodeKind.Pine,gained)==HarvestOutcome.Gathered&&gatherer.Bag.Count(Item.Wood)==2&&gatherer.Bag.Count(Item.Sticks)==1&&gained.Count==2,"A pine gives logs and sticks");
Check(gatherer.TryHarvest(2,NodeKind.Rock)==HarvestOutcome.Gathered&&gatherer.Bag.Count(Item.Stone)==2,"A rock gives stone");
Check(gatherer.TryHarvest(3,NodeKind.BerryBush)==HarvestOutcome.Gathered&&gatherer.Bag.Count(Item.Berries)==2&&gatherer.Bag.Count(Item.Fibre)==1,"A bush gives berries and fibre");
Check(gatherer.TryHarvest(4,NodeKind.LeafyTree)==HarvestOutcome.Gathered&&gatherer.Bag.Count(Item.Sticks)==3&&gatherer.Bag.Count(Item.Fibre)==2,"A leafy tree gives sticks and bark fibre");
{var palms=new SurvivalRules(Blank());HarvestOutcome last=HarvestOutcome.Refused;for(int i=0;i<4;i++){last=palms.TryHarvest(9,NodeKind.Palm);palms.Tick(.25f,false,false,false);palms.Tick(.25f,false,false,false);palms.Tick(.25f,false,false,false);palms.Tick(.25f,false,false,false);}
Check(last==HarvestOutcome.UsedUp&&palms.Bag.Count(Item.Leaves)==8&&palms.Bag.Count(Item.Coconut)==2&&palms.IsUsedUp(9,NodeKind.Palm),"A felled palm gives fronds, then coconuts as it comes down");
Check(palms.TryHarvest(9,NodeKind.Palm)==HarvestOutcome.Refused&&palms.Bag.Count(Item.Leaves)==8,"A used-up node gives nothing more");
Check(!palms.TryRegrow(9,NodeKind.Palm),"A felled tree does not grow back at once");
var later=new SaveData{minutes=palms.Minutes+ResourceCatalog.Get(NodeKind.Palm).RegrowDays*Balance.MinutesPerDay+1,resources=palms.Capture(0,0,0).resources};
var grown=new SurvivalRules(later);Check(grown.TryRegrow(9,NodeKind.Palm)&&!grown.IsUsedUp(9,NodeKind.Palm)&&grown.Hits(9)==0,"A felled tree has grown back after its regrowth time");}
{var quarry=new SurvivalRules(new SaveData{minutes=5000});for(int i=0;i<3;i++){quarry.TryHarvest(5,NodeKind.Rock);for(int t=0;t<8;t++)quarry.Tick(.25f,false,false,false);}
var muchLater=new SurvivalRules(new SaveData{minutes=400000,resources=quarry.Capture(0,0,0).resources});
Check(quarry.IsUsedUp(5,NodeKind.Rock)&&!muchLater.TryRegrow(5,NodeKind.Rock)&&muchLater.IsUsedUp(5,NodeKind.Rock),"A mined-out rock never comes back");}
{var full=new SurvivalRules(With((Item.Stone,29)));Check(full.TryHarvest(1,NodeKind.Rock)==HarvestOutcome.Gathered&&full.Bag.Count(Item.Stone)==30,"A nearly full stack takes only what fits");
Check(full.TryHarvest(1,NodeKind.Rock)==HarvestOutcome.BagFull&&full.Hits(1)==1&&full.Stamina==Balance.MaxVital-Balance.HarvestStaminaCost,"A full bag refuses the blow without wasting the node or stamina");}
Check(new Inventory(new System.Collections.Generic.List<ItemRecord>{new ItemRecord{item=0,count=99999},new ItemRecord{item=0,count=3},new ItemRecord{item=77,count=5},new ItemRecord{item=2,count=-4}}) is Inventory cleaned&&cleaned.Count(Item.Wood)==ItemCatalog.Get(Item.Wood).MaxCarry&&cleaned.Count(Item.Stone)==0,"Item stacks from a save are merged, clamped and stripped of unknown items");
{var bag=new SurvivalRules(With((Item.Wood,3),(Item.Stone,1))).Bag;var cost=ItemCatalog.List((Item.Wood,2),(Item.Stone,2));
Check(!bag.Spend(cost)&&bag.Count(Item.Wood)==3&&bag.Spend(ItemCatalog.List((Item.Wood,2),(Item.Stone,1)))&&bag.Count(Item.Wood)==1&&bag.Count(Item.Stone)==0,"A cost is paid in full or not at all");}
var eater=new SurvivalRules(new SaveData{hunger=20,items=With((Item.Berries,1),(Item.Coconut,1)).items});
Check(eater.TryEat()&&eater.Bag.Count(Item.Berries)==0&&eater.Hunger==43&&eater.TryEat()&&eater.Bag.Count(Item.Coconut)==0&&eater.Hunger==77&&!eater.TryEat(),"Food is eaten in bag order and each kind restores its own amount");
var sated=new SurvivalRules(new SaveData{hunger=100});Check(!sated.TryEat()&&sated.Bag.Count(Item.Berries)==Balance.StartBerries,"Full hunger does not waste food");
var starve=new SurvivalRules(new SaveData{health=1,hunger=0,minutes=1200});
starve.Tick(.25f,false,false,false);starve.Tick(.25f,false,false,false);
Check(starve.Dead&&starve.TryHarvest(1,NodeKind.Pine)==HarvestOutcome.Refused&&!starve.TryEat(),"Hunger and night exposure cause death and block actions");
var outside=new SurvivalRules(new SaveData{minutes=1200,health=50});outside.Tick(.25f,false,false,false);
var inside=new SurvivalRules(new SaveData{minutes=1200,health=50});inside.Tick(.25f,false,false,true);
Check(outside.Health<inside.Health&&inside.Health==50,"Shelter protects from night exposure");
inside.Tick(.25f,false,true,false);Check(inside.Health>50,"Fire heals a fed survivor");
var tired=new SurvivalRules(new SaveData{stamina=3});Check(tired.TryHarvest(1,NodeKind.Pine)==HarvestOutcome.Tired,"Exhausted survivor cannot harvest");
tired.Tick(.25f,false,false,false);tired.Tick(.25f,false,false,false);Check(tired.TryHarvest(1,NodeKind.Pine)==HarvestOutcome.Gathered,"Rest restores stamina for harvesting");
{var sleeper=new SurvivalRules(new SaveData{minutes=1300,hunger=50,stamina=10});
Check(sleeper.TrySleep(false,false)==SleepOutcome.Exposed&&sleeper.Minutes==1300,"Sleeping in the open at night is refused");
Check(sleeper.TrySleep(false,true)==SleepOutcome.Slept&&sleeper.Day==2&&sleeper.MinuteOfDay==Balance.NightEndMinutes&&sleeper.Stamina==100&&sleeper.Hunger==50-Balance.SleepHunger,"Sleeping under a roof passes the night and costs some hunger");
Check(sleeper.TrySleep(true,true)==SleepOutcome.NotNight,"There is no sleeping by day");}

// ---------- Building: placement ----------
var builder=new SurvivalRules(Rich());
Placement first=BuildRules.Resolve(PieceKind.Foundation,Down(campX,campZ),builder.Structures);
Check(first.Allowed&&!first.Snapped&&Near(first.Y,campY+PieceCatalog.DeckThickness)&&first.On==StructureRecord.OnGround,"A foundation is placed freely on level ground, its deck just above it");
var deck=builder.TryPlace(first);
Check(deck!=null&&builder.Structures.Count==1&&builder.Bag.Count(Item.Wood)==36&&builder.Bag.Count(Item.Stone)==28,"Placing a piece takes its cost from the bag");
Check(BuildRules.Resolve(PieceKind.Foundation,Down(campX+.3f,campZ+.2f),builder.Structures).Issue==PlacementIssue.Overlap,"A piece cannot be built into another");
Placement beside=BuildRules.Resolve(PieceKind.Foundation,Down(campX+2.4f,campZ+.3f),builder.Structures);
Check(beside.Allowed&&beside.Snapped&&Near(beside.X,campX+2)&&Near(beside.Z,campZ)&&Near(beside.Y,deck.y),"A second foundation snaps flush against the first");
Placement farOff=BuildRules.Resolve(PieceKind.Foundation,Down(campX+4.5f,campZ),builder.Structures);
Check(farOff.Allowed&&!farOff.Snapped&&Near(farOff.X,campX+4.5f),"Away from any socket a piece is placed freely");
Placement turned=BuildRules.Resolve(PieceKind.Foundation,Down(campX-5,campZ,yaw:37,turns:1),builder.Structures);
Check(turned.Allowed&&Near(turned.Yaw,75),"A free piece follows the builder's facing in steps and the rotate key adds an eighth turn");
Placement wall=BuildRules.Resolve(PieceKind.Wall,At(campX+.1f,deck.y,campZ+.7f,0,-1,.3f),builder.Structures);
Check(wall.Allowed&&wall.Snapped&&Near(wall.X,campX)&&Near(wall.Z,campZ+1)&&Near(wall.Y,deck.y)&&Near(wall.Yaw,0)&&wall.On==deck.id,"A wall snaps to the nearest edge of a foundation and is carried by it");
var north=builder.TryPlace(wall);
Check(BuildRules.Resolve(PieceKind.Wall,At(campX+.1f,deck.y,campZ+.9f,0,-1,.3f),builder.Structures) is Placement again&&!(again.Snapped&&Near(again.Z,campZ+1)&&Near(again.X,campX)&&again.Allowed),"An occupied socket is not offered twice");
Check(BuildRules.Check(PieceKind.Wall,campX,deck.y,campZ+.92f,0,StructureRecord.OnGround,builder.Structures)==PlacementIssue.Overlap&&BuildRules.Check(PieceKind.Wall,campX+.5f,deck.y,campZ+1,0,deck.id,builder.Structures)==PlacementIssue.Overlap,"Two walls lying along each other overlap, however slightly");
Placement east=BuildRules.Resolve(PieceKind.Wall,At(campX+.8f,deck.y,campZ,.3f,-1,0),builder.Structures);
Check(east.Allowed&&Near(east.X,campX+1)&&Near(east.Z,campZ)&&Near(east.Yaw,90),"Walls meet at a corner without counting as overlapping");
builder.TryPlace(east);
Placement door=BuildRules.Resolve(PieceKind.Doorway,At(campX,deck.y,campZ-.8f,0,-1,-.3f),builder.Structures);
Check(door.Allowed&&Near(door.Z,campZ-1)&&Near(door.Yaw,180)&&builder.TryPlace(door)!=null,"A doorway takes a wall's place on an edge");
Check(PieceCatalog.Get(PieceKind.Doorway).Solids.Length==3&&PieceCatalog.DoorWidth>.8f&&PieceCatalog.DoorHeight>2,"A doorway blocks only at its sides and lintel and is wide and tall enough to walk through");
Placement post=BuildRules.Resolve(PieceKind.Pillar,At(campX-.9f,deck.y,campZ+.9f,0,-1,0),builder.Structures);
Check(post.Allowed&&Near(post.X,campX-1)&&Near(post.Z,campZ+1)&&post.On==deck.id,"A pillar snaps to a foundation corner beside the walls");
Check(BuildRules.Resolve(PieceKind.Roof,Down(campX+9,campZ),builder.Structures).Issue==PlacementIssue.NeedsSupport,"A roof cannot be placed on the bare ground");
// Looking up at the inner face of the north wall, near its top, from inside the hut.
Placement roof=BuildRules.Resolve(PieceKind.Roof,At(campX,deck.y+2.2f,campZ+.92f,0,.5f,.6f),builder.Structures);
Check(roof.Allowed&&Near(roof.X,campX)&&Near(roof.Z,campZ)&&Near(roof.Y,deck.y+PieceCatalog.WallHeight)&&roof.On!=StructureRecord.OnGround,"Looking at the inside of a wall puts the roof panel over the room");
Check(BuildRules.Resolve(PieceKind.Roof,At(campX,deck.y+2.2f,campZ+1.08f,0,.5f,-.6f),builder.Structures) is Placement porch&&porch.Allowed&&Near(porch.Z,campZ+2),"Looking at the outside of a wall puts the roof panel outside it");
{var aim=At(campX,deck.y+2.2f,campZ+.92f,0,.5f,.6f);aim.Turns=1;Check(Near(BuildRules.Resolve(PieceKind.Roof,aim,builder.Structures).Yaw,90),"The rotate key turns a snapped roof panel a quarter turn");}
var thatch=builder.TryPlace(roof);
Placement eave=BuildRules.Resolve(PieceKind.Roof,new BuildAim{X=campX,Y=deck.y+2.5f,Z=campZ+1.8f,DirectionY=1,BuilderX=campX,BuilderZ=campZ},builder.Structures);
Check(eave.Allowed&&Near(eave.Z,campZ+2)&&eave.On==north.id,"A roof panel can also sit on the outer side of a wall");
Placement hung=BuildRules.Resolve(PieceKind.Roof,new BuildAim{X=campX-2,Y=deck.y+2.5f,Z=campZ,DirectionY=1,BuilderX=campX,BuilderZ=campZ},builder.Structures);
Check(hung.Allowed&&hung.On==thatch.id,"A roof panel may hang one panel out from a supported one");
var overhang=builder.TryPlace(hung);
Check(BuildRules.Resolve(PieceKind.Roof,new BuildAim{X=campX-4,Y=deck.y+2.5f,Z=campZ,DirectionY=1,BuilderX=campX-2,BuilderZ=campZ},builder.Structures).Issue==PlacementIssue.NeedsSupport,"A second panel out with nothing under it needs support");
Check(builder.TryDismantle(overhang.id)==DismantleOutcome.Done,"The hanging panel comes down again");
Check(BuildRules.Resolve(PieceKind.Wall,At(campX+2.6f,deck.y,campZ+.9f,0,-1,.3f),builder.Structures) is Placement onward&&onward.Allowed&&Near(onward.X,campX+2)&&Near(onward.Z,campZ+1)&&onward.On==StructureRecord.OnGround,"A wall can continue past the deck's edge, standing on its own ground");
Check(builder.ShelteredAt(campX+.4f,deck.y,campZ-.3f)&&!builder.ShelteredAt(campX+3,campY,campZ)&&!builder.ShelteredAt(campX,deck.y+4,campZ),"Standing under a roof is sheltered; beside it or on top of it is not");
Check(builder.HasShelter&&!builder.HasFire,"Walls and a roof make a shelter");
Placement bed=BuildRules.Resolve(PieceKind.Bed,Down(campX+.3f,campZ),builder.Structures);
Check(!bed.Snapped&&Near(bed.Y,deck.y),"Camp items stand on the deck of a foundation");
Placement fire=BuildRules.Resolve(PieceKind.Campfire,Down(campX+3.5f,campZ-2.5f),builder.Structures);
Check(fire.Allowed&&Near(fire.Y,campY)&&builder.TryPlace(fire)!=null&&builder.HasFire&&builder.WarmAt(campX+2,campZ-2)&&!builder.WarmAt(campX+12,campZ),"A campfire stands on open ground and warms what is near it");

// ---------- Building: the ground ----------
{var none=new System.Collections.Generic.List<StructureRecord>();
float seaX=0,seaZ=0,steepX=0,steepZ=0;bool sea=false,steep=false;
for(int x=-180;x<=180&&!(sea&&steep);x+=3)for(int z=-180;z<=180;z+=3){float h=IslandShape.Height(x,z);
if(!sea&&h<-.5f&&h>-3){sea=true;seaX=x;seaZ=z;}if(!steep&&h>8&&IslandShape.Slope(x,z)>1.3f){steep=true;steepX=x;steepZ=z;}}
Check(sea&&BuildRules.Resolve(PieceKind.Foundation,Down(seaX,seaZ),none).Issue==PlacementIssue.InWater,"Nothing can be built in the water");
Check(steep&&BuildRules.Resolve(PieceKind.Foundation,Down(steepX,steepZ),none).Issue==PlacementIssue.Uneven,"A cliff is too uneven for a foundation");
Check(BuildRules.Resolve(PieceKind.Campfire,Down(steepX,steepZ),none).Issue==PlacementIssue.Uneven,"A cliff is too uneven for a campfire");
var reach=Down(campX,campZ);reach.BuilderX=campX+Balance.BuildReach+2;Check(BuildRules.Resolve(PieceKind.Foundation,reach,none).Issue==PlacementIssue.OutOfReach,"A piece cannot be placed beyond the builder's reach");
Check(BuildRules.Check(PieceKind.Pillar,500,3,0,0,StructureRecord.OnGround,none)==PlacementIssue.OutOfWorld&&BuildRules.Check(PieceKind.Pillar,float.NaN,3,0,0,StructureRecord.OnGround,none)==PlacementIssue.OutOfWorld,"Positions off the map or not numbers are rejected");
// An open shed straight on the ground: pillars a cell apart, a beam across, a roof on the beam.
var shed=new SurvivalRules(Rich());float sx=campX-4,sz=campZ+3;
var p1=shed.TryPlace(BuildRules.Resolve(PieceKind.Pillar,Down(sx,sz),shed.Structures));
Placement second=BuildRules.Resolve(PieceKind.Pillar,Down(sx+1.8f,sz+.2f),shed.Structures);
Check(p1!=null&&second.Allowed&&second.Snapped&&Near(second.X,sx+2)&&Near(second.Y,p1.y)&&second.On==StructureRecord.OnGround,"Pillars snap a cell apart at the same level, each standing on its own ground");
shed.TryPlace(second);
Placement beam=BuildRules.Resolve(PieceKind.Beam,new BuildAim{X=sx+.9f,Y=p1.y+2.3f,Z=sz,DirectionY=1,BuilderX=sx,BuilderZ=sz},shed.Structures);
Check(beam.Allowed&&Near(beam.X,sx+1)&&Near(beam.Y,p1.y+PieceCatalog.WallHeight)&&Near(beam.Yaw%180,0)&&beam.On!=StructureRecord.OnGround,"A beam spans from pillar top to pillar top");
var lintel=shed.TryPlace(beam);
Placement shedRoof=BuildRules.Resolve(PieceKind.Roof,new BuildAim{X=sx+1,Y=p1.y+2.5f,Z=sz+.8f,DirectionY=1,BuilderX=sx,BuilderZ=sz},shed.Structures);
Check(shedRoof.Allowed&&shedRoof.On!=StructureRecord.OnGround&&Near(shedRoof.Z,sz+1)&&shed.TryPlace(shedRoof)!=null&&shed.ShelteredAt(sx+1,p1.y,sz+1),"A roof panel rests on the pillars and beam of an open shed");
Check(shed.TryDismantle(p1.id)==DismantleOutcome.Carrying&&shed.Structures.Count==4&&lintel!=null,"A piece that carries another cannot be dismantled first");}

// ---------- Building: cost, limits, dismantling ----------
{var poor=new SurvivalRules(With((Item.Wood,3),(Item.Stone,2)));Placement spot=BuildRules.Resolve(PieceKind.Foundation,Down(campX,campZ),poor.Structures);
Check(spot.Allowed&&poor.Judge(spot)==PlacementIssue.CannotAfford&&poor.TryPlace(spot)==null&&poor.Bag.Count(Item.Wood)==3&&poor.Structures.Count==0,"A piece the bag cannot pay for is not built and costs nothing");}
{var back=new System.Collections.Generic.List<ItemAmount>();int woodBefore=builder.Bag.Count(Item.Wood),leavesBefore=builder.Bag.Count(Item.Leaves);
Check(builder.TryDismantle(deck.id)==DismantleOutcome.Carrying,"A foundation with walls on it stays up");
Check(builder.TryDismantle(thatch.id,back)==DismantleOutcome.Done&&back.Count==2&&builder.Bag.Count(Item.Leaves)==leavesBefore+3&&!builder.HasShelter,"Dismantling returns half the cost");
Check(builder.TryDismantle(north.id)==DismantleOutcome.Done&&builder.Bag.Count(Item.Wood)==woodBefore+1&&builder.TryDismantle(north.id)==DismantleOutcome.Refused,"Refunds round down and a piece comes down only once");}
{var camper=new SurvivalRules(Rich());int lit=0;for(int i=0;i<Balance.MaxFires+1;i++){var at=BuildRules.Resolve(PieceKind.Campfire,Down(campX-5+i*1.7f,campZ-3),camper.Structures);
if(i<Balance.MaxFires){if(camper.TryPlace(at)!=null)lit++;camper.Bag.Add(Item.Wood,40);camper.Bag.Add(Item.Stone,30);}else Check(lit==Balance.MaxFires&&camper.Judge(at)==PlacementIssue.LimitReached&&camper.TryPlace(at)==null,"Campfire count is bounded");}}
{var winner=new SurvivalRules(Rich());float y=campY;
foreach(var kind in new[]{PieceKind.Wall,PieceKind.Wall})winner.TryPlace(BuildRules.Resolve(kind,Down(campX,campZ+(winner.Structures.Count==0?0:3)),winner.Structures));
winner.TryPlace(BuildRules.Resolve(PieceKind.Roof,new BuildAim{X=campX,Y=y+2.5f,Z=campZ+.8f,DirectionY=1,BuilderX=campX,BuilderZ=campZ},winner.Structures));
winner.TryPlace(BuildRules.Resolve(PieceKind.Campfire,Down(campX+3,campZ-3),winner.Structures));
for(int i=0;i<600;i++)winner.Tick(.25f,false,true,true);
Check(winner.Structures.Count==4&&winner.Won&&winner.Day>=2,"Two walls, a roof and a fire unlock the survival objective on day two");}

// ---------- Saves ----------
var sanitized=new SurvivalRules(new SaveData{quest=~0,health=float.NaN,hunger=float.PositiveInfinity,x=float.NaN,minutes=-1,items=null,
    structures=new System.Collections.Generic.List<StructureRecord>{new StructureRecord{id=1,kind=99},new StructureRecord{id=2,kind=3,on=40,y=3},new StructureRecord{id=3,kind=0,x=float.NaN},new StructureRecord{id=4,kind=1},new StructureRecord{id=4,kind=1},new StructureRecord{id=5,kind=3,on=4,y=2.4f},new StructureRecord{id=6,kind=3,on=6}}});
Check(sanitized.Capture(0,0,0).quest==QuestCatalog.AllBits&&sanitized.Health==100&&sanitized.Hunger==85&&sanitized.Minutes==0&&sanitized.Bag.Count(Item.Wood)==0,"Invalid numeric save data is sanitized");
Check(sanitized.Structures.Count==2&&sanitized.Structures[0].id==4&&sanitized.Structures[1].id==5,"Unknown, misplaced, duplicate and unsupported pieces are dropped from a save");
{var old=new SaveDataV1{version=1,wood=5,stone=3,berries=2,pieces=6,totalWood=20,health=80,hunger=60,stamina=70,minutes=900,x=1,z=2,won=true};
old.fires.Add(new SaveDataV1.Fire{x=campX+3,z=campZ});old.resources.Add(new ResourceRecord{id=7,hits=2});
var moved=new SurvivalRules(SaveMigration.FromV1(old));
Check(moved.Bag.Count(Item.Wood)==19&&moved.Bag.Count(Item.Stone)==3&&moved.Bag.Count(Item.Berries)==2&&moved.Health==80&&moved.Minutes==900&&moved.Won&&moved.Hits(7)==2,"A first-format save keeps its counters and pays the old shelter back in wood");
Check(moved.Structures.Count==1&&moved.HasFire&&moved.WarmAt(campX+3,campZ)&&Near(moved.Structures[0].y,campY),"A first-format save keeps its campfires as campfire pieces");}
// ---------- The island ----------
Check(IslandShape.Height(IslandShape.SpawnX,IslandShape.SpawnZ)>0.3f&&IslandShape.BiomeAt(IslandShape.SpawnX,IslandShape.SpawnZ)==Biome.Beach,"A new journey starts on a dry beach");
Check(IslandShape.CanStand(IslandShape.SpawnX,IslandShape.SpawnZ)&&IslandShape.CanStand(IslandShape.CampX,IslandShape.CampZ),"Spawn and camp are standable");
Check(MathF.Abs(IslandShape.Height(IslandShape.CampX+3,IslandShape.CampZ-3)-IslandShape.CampHeight)<0.01f&&IslandShape.CampHeight>1.7f,"The camp plot is level and above the beach");
{bool ringed=true;for(int i=-190;i<=190;i+=5)ringed&=IslandShape.Height(i,-190)<0&&IslandShape.Height(i,190)<0&&IslandShape.Height(-190,i)<0&&IslandShape.Height(190,i)<0;Check(ringed,"The sea surrounds the island on every side");}
Check(!IslandShape.CanStand(0,-191)&&!IslandShape.CanStand(500,0),"Deep water and the world edge cannot be walked on");
{float highest=0;int land=0,total=0;for(int x=-190;x<=190;x+=4)for(int z=-190;z<=190;z+=4){float h=IslandShape.Height(x,z);highest=MathF.Max(highest,h);total++;if(h>0)land++;}
Check(highest>35&&highest<80,"The mountain rises well above the hills ("+highest+" m)");Check(land>total/5&&land<total*3/5,"Land covers a sensible share of the map ("+land*100/total+"%)");}
Check(IslandShape.Height(12.5f,-40.25f)==IslandShape.Height(12.5f,-40.25f)&&Noise.Value(3.7f,9.1f,5)>=0&&Noise.Value(3.7f,9.1f,5)<=1,"Terrain noise is repeatable and bounded");
Check(MathF.Abs(IslandShape.Slope(20,30)-MathF.Sqrt(GradientSquared(20,30)))<1e-5f,"Slope is the length of the ground's gradient");
float GradientSquared(float x,float z){IslandShape.Gradient(x,z,out float alongX,out float alongZ);return alongX*alongX+alongZ*alongZ;}
Check(MathF.Abs(MoonCycle.Phase(700)-MoonCycle.Phase(700+MoonCycle.Days*Balance.MinutesPerDay))<1e-3f&&MoonCycle.Phase(700)!=MoonCycle.Phase(700+Balance.MinutesPerDay),"The moon's phase repeats every cycle and changes from day to day");
Check(MoonCycle.LitShare(0)<1e-4f&&MathF.Abs(MoonCycle.LitShare(.25f)-.5f)<1e-4f&&MoonCycle.LitShare(.5f)>.9999f,"The moon is dark when new, half lit at the quarter and fully lit when full");
Check(MoonCycle.LitShare(MoonCycle.Phase(Balance.MinutesPerDay))>.9f,"The first midnight of a journey is moonlit");
Check(sanitized.Capture(1,2,3).version==3,"Save schema is explicitly versioned");
bool rejected=false;try{new SurvivalRules(new SaveData{version=99});}catch(ArgumentException){rejected=true;}Check(rejected,"Unknown save versions are rejected");
{var persisted=new SaveData();var before=new SurvivalRules(persisted);before.Bag.Add(Item.Wood,30);before.Bag.Add(Item.Fibre,9);before.Bag.Add(Item.Sticks,9);before.Bag.Add(Item.Rope,5);
for(int i=0;i<4;i++){before.TryHarvest(42,NodeKind.LeafyTree);for(int t=0;t<8;t++)before.Tick(.25f,false,false,false);}
var placed=before.TryPlace(BuildRules.Resolve(PieceKind.Foundation,Down(campX,campZ),before.Structures));
var carried=before.TryPlace(BuildRules.Resolve(PieceKind.Wall,At(campX,placed.y,campZ+.7f,0,-1,.3f),before.Structures));
before.Capture(12,9,40);var options=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
var restored=new SurvivalRules(System.Text.Json.JsonSerializer.Deserialize<SaveData>(System.Text.Json.JsonSerializer.Serialize(persisted,options),options)!);
Check(restored.IsUsedUp(42,NodeKind.LeafyTree)&&restored.Capture(12,9,40).x==12&&restored.Bag.Count(Item.Fibre)==before.Bag.Count(Item.Fibre)&&restored.Bag.Count(Item.Wood)==before.Bag.Count(Item.Wood),"State DTO preserves the bag and depleted resources across serialization");
Check(restored.Structures.Count==2&&restored.Structures[1].on==placed.id&&Near(restored.Structures[1].z,carried.z)&&restored.Structures[1].kind==(int)PieceKind.Wall,"State DTO preserves built pieces and what carries them");
var next=restored.TryPlace(BuildRules.Resolve(PieceKind.Pillar,Down(campX+6,campZ),restored.Structures));restored.Bag.Add(Item.Wood,10);
Check(next!=null&&next.id!=placed.id&&next.id!=carried.id,"Piece ids stay unique after a reload");}
var fresh=new SurvivalRules(new SaveData());Check(fresh.Hits(42)==0&&fresh.Structures.Count==0&&!fresh.Won&&fresh.Bag.Count(Item.Wood)==Balance.StartWood,"New journey starts clean");
foreach(var piece in PieceCatalog.All)Check(piece.Cost.Length>0&&piece.Solids.Length>0&&piece.Bounds.HalfX>0,"Piece is fully defined: "+piece.Kind);
foreach(Item item in Enum.GetValues(typeof(Item)))Check(ItemCatalog.Get(item).MaxCarry>0,"Item is defined: "+item);
// ---------- Crafting and tools ----------
{var maker=new SurvivalRules(With((Item.Fibre,5),(Item.Sticks,4),(Item.Stone,5)));
Check(maker.TryCraft(CraftCatalog.Get(Item.StoneAxe))==CraftOutcome.Missing&&maker.Bag.Count(Item.Sticks)==4,"A tool cannot be made without rope, and a failed attempt costs nothing");
Check(maker.TryCraft(CraftCatalog.Get(Item.Rope))==CraftOutcome.Made&&maker.Bag.Count(Item.Rope)==1&&maker.Bag.Count(Item.Fibre)==2,"Three fibres twist into one rope");
Check(maker.TryCraft(CraftCatalog.Get(Item.Rope))==CraftOutcome.Missing,"Two fibres are not enough for a rope");
Check(maker.TryCraft(CraftCatalog.Get(Item.StoneAxe))==CraftOutcome.Made&&maker.Bag.Count(Item.StoneAxe)==1&&maker.Bag.Count(Item.Rope)==0&&maker.Bag.Count(Item.Sticks)==2&&maker.Bag.Count(Item.Stone)==3,"A stone axe is a stone head bound to a stick handle with rope");
maker.Bag.Add(Item.Rope,1);
Check(maker.TryCraft(CraftCatalog.Get(Item.StoneAxe))==CraftOutcome.NoRoom&&maker.Bag.Count(Item.Rope)==1,"A second axe is not made while one is carried");
Check(maker.TryCraft(CraftCatalog.Get(Item.StonePick))==CraftOutcome.Made&&maker.Bag.Count(Item.StonePick)==1,"A stone pick is made the same way");}
foreach(var recipe in CraftCatalog.All)Check(recipe.Amount>0&&recipe.Cost.Length>0&&ItemCatalog.Known((int)recipe.Result),"Recipe is fully defined: "+recipe.Result);
{var bare=new SurvivalRules(Blank());var axed=new SurvivalRules(With((Item.StoneAxe,1)));var got=new System.Collections.Generic.List<ItemAmount>();
int bareBlows=0,axeBlows=0;HarvestOutcome blow=axed.TryHarvest(1,NodeKind.Pine,got);
Check(blow==HarvestOutcome.Gathered&&axed.Hits(1)==Balance.ToolStrikes&&axed.Bag.Count(Item.Wood)==5&&axed.Bag.Count(Item.Sticks)==2&&got.Count==2&&got[0].Amount==5,"One blow with the axe is worth two bare-handed ones and wastes less wood, reported once per item");
axeBlows=1;while(!axed.IsUsedUp(1,NodeKind.Pine)){axed.TryHarvest(1,NodeKind.Pine);axeBlows++;for(int t=0;t<8;t++)axed.Tick(.25f,false,false,false);}
while(!bare.IsUsedUp(1,NodeKind.Pine)){bare.TryHarvest(1,NodeKind.Pine);bareBlows++;for(int t=0;t<8;t++)bare.Tick(.25f,false,false,false);}
Check(axeBlows==3&&bareBlows==5&&axed.Bag.Count(Item.Wood)==15&&bare.Bag.Count(Item.Wood)==12&&axed.Bag.Count(Item.Sticks)==bare.Bag.Count(Item.Sticks),"An axe fells a pine in fewer blows and gets more wood out of it");
Check(axed.TryHarvest(2,NodeKind.Rock)==HarvestOutcome.Gathered&&axed.Hits(2)==1&&axed.Bag.Count(Item.Stone)==2&&!axed.HasToolFor(NodeKind.Rock)&&!axed.HasToolFor(NodeKind.BerryBush),"An axe is no help on a rock, and nothing helps with a bush");
var miner=new SurvivalRules(With((Item.StonePick,1)));
Check(miner.TryHarvest(2,NodeKind.Rock)==HarvestOutcome.Gathered&&miner.Hits(2)==2&&miner.Bag.Count(Item.Stone)==5&&miner.TryHarvest(2,NodeKind.Rock)==HarvestOutcome.UsedUp&&miner.Bag.Count(Item.Stone)==8,"A pick breaks a rock in two blows instead of three and gets more stone");}
{bool lashedWithRope=true,rawFibre=false;foreach(var piece in PieceCatalog.All)foreach(var cost in piece.Cost){rawFibre|=cost.Item==Item.Fibre;}
foreach(var kind in new[]{PieceKind.Wall,PieceKind.Doorway,PieceKind.Roof,PieceKind.Beam,PieceKind.Bed,PieceKind.Door,PieceKind.Crate})lashedWithRope&=Array.Exists(PieceCatalog.Get(kind).Cost,c=>c.Item==Item.Rope);
Check(lashedWithRope&&!rawFibre,"Every lashed piece costs rope, and none takes raw fibre");}

// ---------- Doors, crates, fire and free placement ----------
{var home=new SurvivalRules(Rich());
var floor=home.TryPlace(BuildRules.Resolve(PieceKind.Foundation,Down(campX,campZ),home.Structures));
var way=home.TryPlace(BuildRules.Resolve(PieceKind.Doorway,At(campX,floor.y,campZ-.8f,0,-1,-.3f),home.Structures));
Check(BuildRules.Resolve(PieceKind.Door,Down(campX+9,campZ),home.Structures).Issue==PlacementIssue.NeedsSupport,"A door cannot stand without a doorway");
Placement leaf=BuildRules.Resolve(PieceKind.Door,At(campX+.2f,floor.y+1,campZ-1,0,-.2f,-1),home.Structures);
Check(leaf.Allowed&&leaf.Snapped&&leaf.On==way.id&&Near(leaf.X,way.x)&&Near(leaf.Z,way.z)&&Near(leaf.Y,way.y+PieceCatalog.DoorHeight/2)&&Near(leaf.Yaw,way.yaw),"A door hangs in the opening of a doorway, sharing its space");
var swing=home.TryPlace(leaf);
Check(swing!=null&&BuildRules.Resolve(PieceKind.Door,At(campX+.2f,floor.y+1,campZ-1,0,-.2f,-1),home.Structures).Issue==PlacementIssue.Overlap,"A doorway takes one door only");
Check(!swing.open&&home.TryToggleDoor(swing.id)&&swing.open&&home.TryToggleDoor(swing.id)&&!swing.open&&!home.TryToggleDoor(way.id)&&!home.TryToggleDoor(999),"A door opens and shuts; nothing else does");
Check(home.TryDismantle(way.id)==DismantleOutcome.Carrying,"A doorway cannot be taken down from around its door");
var d=PieceCatalog.Get(PieceKind.Door);Check(d.Opens&&d.Inset&&d.Solids.Length==1&&d.Bounds.HalfX*2<=PieceCatalog.DoorWidth&&d.Bounds.HalfY*2<=PieceCatalog.DoorHeight,"A shut door fills the opening and blocks it");

Placement box=BuildRules.Resolve(PieceKind.Crate,Down(campX+.2f,campZ+.2f),home.Structures);
var crate=home.TryPlace(box);var store=home.Storage(crate.id);
Check(crate!=null&&Near(crate.y,floor.y)&&store!=null&&store.IsEmpty&&home.Storage(way.id)==null&&home.Storage(999)==null,"A crate stands on the deck and holds things; other pieces do not");
int woodHeld=home.Bag.Count(Item.Wood);
Check(home.Transfer(crate.id,Item.Wood,5,true)==5&&store.Count(Item.Wood)==5&&home.Bag.Count(Item.Wood)==woodHeld-5,"Items move from the bag into a crate");
Check(home.Transfer(crate.id,Item.Wood,999,true)==woodHeld-5&&home.Bag.Count(Item.Wood)==0&&home.Transfer(crate.id,Item.Wood,1,true)==0,"Only what the bag holds can be stored");
home.Bag.Add(Item.Wood,40);home.Transfer(crate.id,Item.Wood,40,true);home.Bag.Add(Item.Wood,40);home.Transfer(crate.id,Item.Wood,40,true);home.Bag.Add(Item.Wood,40);
Check(store.Limit(Item.Wood)==ItemCatalog.Get(Item.Wood).MaxCarry*Balance.CrateStackScale&&home.Transfer(crate.id,Item.Wood,40,true)==store.Limit(Item.Wood)-(woodHeld+80)&&store.Room(Item.Wood)==0,"A crate holds several bag-loads of an item and no more");
home.Transfer(crate.id,Item.Wood,999,false);
Check(home.Bag.Count(Item.Wood)==ItemCatalog.Get(Item.Wood).MaxCarry&&store.Count(Item.Wood)>0&&home.Transfer(crate.id,Item.Wood,1,false)==0,"Taking out stops when the bag is full");
Check(home.TryDismantle(crate.id)==DismantleOutcome.NotEmpty&&home.Structures.Contains(crate),"A crate with things in it is not taken down");
Check(home.TryDismantle(floor.id)==DismantleOutcome.Carrying,"A foundation is not taken from under a crate standing on its deck");
home.TryToggleDoor(swing.id);home.Capture(3,4,5);
var options=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
var reloaded=new SurvivalRules(System.Text.Json.JsonSerializer.Deserialize<SaveData>(System.Text.Json.JsonSerializer.Serialize(home.Capture(3,4,5),options),options)!);
Check(reloaded.Storage(crate.id).Count(Item.Wood)==store.Count(Item.Wood)&&BuildRules.Find(reloaded.Structures,swing.id).open&&reloaded.Structures.Count==home.Structures.Count,"An open door and a crate's contents survive saving and loading");
home.Bag.Remove(Item.Wood,40);while(store.Count(Item.Wood)>0){home.Transfer(crate.id,Item.Wood,40,false);home.Bag.Remove(Item.Wood,40);}
Check(store.IsEmpty&&home.TryDismantle(crate.id)==DismantleOutcome.Done&&home.Storage(crate.id)==null,"An emptied crate comes down");
home.Bag.Add(Item.Wood,40);
Check(home.TryDismantle(swing.id)==DismantleOutcome.Done&&home.TryDismantle(way.id)==DismantleOutcome.Done&&home.TryDismantle(floor.id)==DismantleOutcome.Done&&home.Structures.Count==0,"With the door, the doorway and the crate gone the foundation comes down too");}
{var tampered=new SurvivalRules(new SaveData{structures=new System.Collections.Generic.List<StructureRecord>{
    new StructureRecord{id=1,kind=(int)PieceKind.Wall,open=true,items=new System.Collections.Generic.List<ItemRecord>{new ItemRecord{item=0,count=5}}},
    new StructureRecord{id=2,kind=(int)PieceKind.Crate,x=5,items=new System.Collections.Generic.List<ItemRecord>{new ItemRecord{item=0,count=99999},new ItemRecord{item=77,count=3}}},
    new StructureRecord{id=3,kind=(int)PieceKind.Crate,x=9,items=null}}});
Check(!tampered.Structures[0].open&&tampered.Structures[0].items.Count==0&&tampered.Storage(2).Count(Item.Wood)==tampered.Storage(2).Limit(Item.Wood)&&tampered.Storage(3).IsEmpty,"Only doors open and only crates store, and a crate's saved stacks are clamped");}
{var camp=new SurvivalRules(Rich());float sx=campX-4,sz=campZ+3;
var p1=camp.TryPlace(BuildRules.Resolve(PieceKind.Pillar,Down(sx,sz),camp.Structures));camp.TryPlace(BuildRules.Resolve(PieceKind.Pillar,Down(sx+1.8f,sz+.2f),camp.Structures));
camp.TryPlace(BuildRules.Resolve(PieceKind.Beam,new BuildAim{X=sx+.9f,Y=p1.y+2.3f,Z=sz,DirectionY=1,BuilderX=sx,BuilderZ=sz},camp.Structures));
Placement cover=BuildRules.Resolve(PieceKind.Roof,new BuildAim{X=sx+1,Y=p1.y+2.5f,Z=sz+.8f,DirectionY=1,BuilderX=sx,BuilderZ=sz},camp.Structures);
// A fire where the roof is about to go: the roof is refused. With the fire elsewhere it goes up.
var early=camp.TryPlace(BuildRules.Resolve(PieceKind.Campfire,Down(sx+1,sz+1.2f),camp.Structures));
Check(early!=null&&BuildRules.Resolve(PieceKind.Roof,new BuildAim{X=sx+1,Y=p1.y+2.5f,Z=sz+.8f,DirectionY=1,BuilderX=sx,BuilderZ=sz},camp.Structures).Issue==PlacementIssue.FireUnderThatch&&camp.TryPlace(cover)==null,"A thatch roof is not put up over a burning fire");
camp.TryDismantle(early.id);var up=camp.TryPlace(cover);
Check(up!=null&&BuildRules.Resolve(PieceKind.Campfire,Down(sx+1,sz+1.2f),camp.Structures).Issue==PlacementIssue.FireUnderThatch,"A campfire is not lit under a thatch roof");
Check(BuildRules.Resolve(PieceKind.Campfire,Down(sx+1,sz+2+PieceCatalog.CampfireRadius-.2f),camp.Structures).Issue==PlacementIssue.FireUnderThatch,"Nor with part of its ring under the eaves");
Check(BuildRules.Resolve(PieceKind.Campfire,Down(sx+1,sz+2+PieceCatalog.CampfireRadius+.3f),camp.Structures).Allowed,"Clear of the eaves a campfire is fine");
Check(BuildRules.Check(PieceKind.Campfire,sx+1,up.y-Balance.FireClearance-1,sz+1,0,StructureRecord.OnGround,new[]{up})!=PlacementIssue.FireUnderThatch,"Thatch far overhead is out of a fire's reach");}
{var free=new SurvivalRules(Rich());var floor=free.TryPlace(BuildRules.Resolve(PieceKind.Foundation,Down(campX,campZ),free.Structures));
var aim=Down(campX+2.35f,campZ+.3f);Placement snapped=BuildRules.Resolve(PieceKind.Foundation,aim,free.Structures);aim.Free=true;Placement loose=BuildRules.Resolve(PieceKind.Foundation,aim,free.Structures);
Check(snapped.Snapped&&Near(snapped.X,campX+2)&&loose.Allowed&&!loose.Snapped&&Near(loose.X,campX+2.35f)&&Near(loose.Z,campZ+.3f),"Asked for free placement, a piece ignores the socket it would have snapped to");
var crowded=Down(campX+1.2f,campZ);crowded.Free=true;
Check(BuildRules.Resolve(PieceKind.Foundation,crowded,free.Structures).Issue==PlacementIssue.Overlap,"Free placement still may not overlap");
var w=free.TryPlace(BuildRules.Resolve(PieceKind.Wall,At(campX+.1f,floor.y,campZ+.7f,0,-1,.3f),free.Structures));
var up=new BuildAim{X=campX,Y=floor.y+2.5f,Z=campZ+1.8f,DirectionY=1,BuilderX=campX,BuilderZ=campZ,Free=true};
Check(BuildRules.Resolve(PieceKind.Roof,up,free.Structures) is Placement held&&held.Allowed&&held.Snapped&&held.On==w.id,"A piece that must be carried still finds its socket");
var cot=free.TryPlace(BuildRules.Resolve(PieceKind.Bed,Down(campX+.3f,campZ-.2f),free.Structures));
Check(cot!=null&&BuildRules.StandsOn(cot,floor)&&!BuildRules.StandsOn(w,floor)&&free.TryDismantle(w.id)==DismantleOutcome.Done&&free.TryDismantle(floor.id)==DismantleOutcome.Carrying,"A foundation is not taken from under a bed standing on its deck");
Check(free.TryDismantle(cot.id)==DismantleOutcome.Done&&free.TryDismantle(floor.id)==DismantleOutcome.Done,"Once the bed is gone the foundation comes down");
var onGround=free.TryPlace(BuildRules.Resolve(PieceKind.Bed,Down(campX+5,campZ),free.Structures));var other=free.TryPlace(BuildRules.Resolve(PieceKind.Foundation,Down(campX-5,campZ),free.Structures));
Check(onGround!=null&&other!=null&&!BuildRules.StandsOn(onGround,other)&&free.TryDismantle(other.id)==DismantleOutcome.Done,"A bed on the ground holds no foundation up");}
foreach(var piece in PieceCatalog.All)Check(!piece.Inset||piece.Footing==Footing.Carried,"Only a carried piece sits inside its host: "+piece.Kind);

// ---------- The opening quest ----------
{var novice=new SurvivalRules(new SaveData());
Check(!novice.Reached(QuestStep.Gather)&&!novice.Reached(QuestStep.Rope)&&!novice.Reached(QuestStep.Tool)&&!novice.Reached(QuestStep.Shelter)&&!novice.Reached(QuestStep.Fire)&&!novice.Reached(QuestStep.Survive),"A new journey has every quest step ahead of it");
for(int i=0;i<3;i++){novice.TryHarvest(1,NodeKind.LeafyTree);for(int t=0;t<8;t++)novice.Tick(.25f,false,false,false);}
Check(novice.Reached(QuestStep.Gather)&&!novice.Reached(QuestStep.Rope),"Holding the sticks, stone and fibre for a first tool completes the gathering step");
novice.TryCraft(CraftCatalog.Get(Item.Rope));
Check(novice.Reached(QuestStep.Rope)&&novice.Reached(QuestStep.Gather)&&novice.Bag.Count(Item.Fibre)==0&&!novice.Reached(QuestStep.Tool),"Twisting a rope completes its step, and using up the fibre does not undo the gathering");
novice.TryCraft(CraftCatalog.Get(Item.StoneAxe));
Check(novice.Reached(QuestStep.Tool)&&novice.Reached(QuestStep.Rope)&&novice.Bag.Count(Item.Rope)==0,"Making a tool completes its step and keeps the rope step done");
var veteran=new SurvivalRules(With((Item.StonePick,1)));
Check(veteran.Reached(QuestStep.Tool)&&veteran.Reached(QuestStep.Rope)&&veteran.Reached(QuestStep.Gather)&&!veteran.Reached(QuestStep.Shelter),"Whoever holds a tool has clearly gathered and twisted rope for it");
var settler=new SurvivalRules(Rich());
foreach(var kind in new[]{PieceKind.Wall,PieceKind.Wall})settler.TryPlace(BuildRules.Resolve(kind,Down(campX,campZ+(settler.Structures.Count==0?0:3)),settler.Structures));
var top=settler.TryPlace(BuildRules.Resolve(PieceKind.Roof,new BuildAim{X=campX,Y=campY+2.5f,Z=campZ+.8f,DirectionY=1,BuilderX=campX,BuilderZ=campZ},settler.Structures));
Check(settler.Reached(QuestStep.Shelter)&&!settler.Reached(QuestStep.Fire),"Two walls and a roof complete the shelter step");
settler.TryDismantle(top.id);var hearth=settler.TryPlace(BuildRules.Resolve(PieceKind.Campfire,Down(campX+3,campZ-3),settler.Structures));
Check(settler.Reached(QuestStep.Shelter)&&!settler.HasShelter&&settler.Reached(QuestStep.Fire)&&!settler.Reached(QuestStep.Survive),"A step once reached stays reached, and lighting a fire completes its own");
settler.TryPlace(BuildRules.Resolve(PieceKind.Roof,new BuildAim{X=campX,Y=campY+2.5f,Z=campZ+.8f,DirectionY=1,BuilderX=campX,BuilderZ=campZ},settler.Structures));
for(int i=0;i<600;i++)settler.Tick(.25f,false,true,true);
Check(settler.Won&&settler.Reached(QuestStep.Survive)&&settler.Capture(0,0,0).quest==QuestCatalog.AllBits-(1<<(int)QuestStep.Tool),"Surviving to day two with shelter and fire completes the last step, whatever was skipped");}

// ---------- Older saves ----------
{string v2="{\"version\":2,\"totalWood\":31,\"nextStructureId\":3,\"health\":77,\"hunger\":50,\"stamina\":90,\"minutes\":2000,\"x\":1,\"z\":2,\"yaw\":3,\"won\":false,"+
"\"items\":[{\"item\":0,\"count\":12},{\"item\":3,\"count\":7}],\"resources\":[{\"id\":4,\"hits\":5,\"goneAt\":900}],"+
"\"structures\":[{\"id\":0,\"kind\":0,\"x\":"+campX.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"y\":"+(campY+.25f).ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"z\":"+campZ.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"yaw\":0,\"on\":-1},{\"id\":2,\"kind\":6,\"x\":10,\"y\":3,\"z\":10,\"yaw\":0,\"on\":-1}]}";
var options=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
var parsed=System.Text.Json.JsonSerializer.Deserialize<SaveData>(v2,options)!;bool refused=false;try{new SurvivalRules(parsed);}catch(ArgumentException){refused=true;}
var carried=new SurvivalRules(SaveMigration.FromV2(parsed));
Check(refused&&carried.Capture(1,2,3).version==SaveData.CurrentVersion&&carried.Health==77&&carried.Bag.Count(Item.Wood)==12&&carried.Bag.Count(Item.Fibre)==7&&carried.Structures.Count==2&&carried.IsUsedUp(4,NodeKind.Pine)&&carried.HasFire&&carried.Reached(QuestStep.Fire)&&!carried.Reached(QuestStep.Tool),"A version-2 save is carried over whole: bag, pieces, used-up nodes, and its quest steps worked out afresh");
Check(!carried.Structures[0].open&&carried.Structures[0].items!=null&&carried.TryCraft(CraftCatalog.Get(Item.Rope))==CraftOutcome.Made,"What a version-2 save never had starts shut, empty and usable");}

// ---------- Moving and striking ----------
{var still=Gait.Mix(0);var stroll=Gait.Mix(1.1f);var pace=Gait.Mix(Locomotion.WalkSpeed);var dash=Gait.Mix(Locomotion.RunSpeed);
Check(still.Idle==1&&still.Moving==0&&still.CycleRate==0,"Standing still shows only the idle");
Check(stroll.Walk==1&&pace.Jog==1&&dash.Sprint==1,"Strolling walks, the normal pace jogs and sprinting sprints");
bool sums=true;for(float s=0;s<=7;s+=.1f){var m=Gait.Mix(s);sums&=MathF.Abs(m.Idle+m.Walk+m.Jog+m.Sprint-1)<.001f;}
Check(sums,"The gait weights always add up to one");
Check(Near(pace.CycleRate*Gait.JogStride,Locomotion.WalkSpeed)&&Near(dash.CycleRate*Gait.SprintStride,Locomotion.RunSpeed)&&Near(stroll.CycleRate*Gait.WalkStride,1.1f),"Each cycle plays just fast enough for its stride to cover the ground moved, so feet do not slide");
var blend=Gait.Mix(2.2f);Check(blend.Walk>0&&blend.Jog>0&&blend.Idle==0,"Between walking and jogging both cycles blend");}
Check(Gait.Footfall(.9f,.1f)==1&&Gait.Footfall(.4f,.6f)==2&&Gait.Footfall(.1f,.4f)==0&&Gait.Footfall(.04f,.05f)==0,"Footfalls are found where the cycle passes each foot's landing, across the wrap too");
{float speed=0,time=0;while(speed<Locomotion.WalkSpeed-.001f&&time<2){speed=Locomotion.NextSpeed(speed,Locomotion.WalkSpeed,.02f,true);time+=.02f;}
float half=0,t2=0;while(half<Locomotion.WalkSpeed/2){half=Locomotion.NextSpeed(half,Locomotion.WalkSpeed,.02f,true);t2+=.02f;}
Check(time>.12f&&time<.4f&&t2<time/2.5f,"Getting up to pace is quick, with most of it in the first moments");
Check(Locomotion.NextSpeed(Locomotion.WalkSpeed,Locomotion.WalkSpeed,.02f,true)==Locomotion.WalkSpeed&&Locomotion.NextSpeed(3.9f,Locomotion.WalkSpeed,1,true)==Locomotion.WalkSpeed&&Locomotion.NextSpeed(.1f,0,1,true)==0,"Speed settles exactly on the wanted pace without overshooting");
float fromRun=Locomotion.RunSpeed-Locomotion.NextSpeed(Locomotion.RunSpeed,0,.02f,true),fromWalk=1.5f-Locomotion.NextSpeed(1.5f,0,.02f,true);
Check(fromRun>fromWalk,"A sprint is braked harder than a stroll");
Check(Locomotion.NextSpeed(0,Locomotion.WalkSpeed,.1f,false)<Locomotion.NextSpeed(0,Locomotion.WalkSpeed,.1f,true),"There is little control in the air");}
foreach(StrikeStyle style in Enum.GetValues(typeof(StrikeStyle))){var p=Strikes.Profile(style);Check(p.Impact>0&&p.Impact<p.Recover&&p.Recover<=p.Length&&p.Impact<.35f,"A "+style+" lands soon after the click and before the arm comes back");}
Check(Strikes.Choose(NodeKind.Pine,true,true,HeldTool.Pick,0)==StrikeStyle.Chop&&Strikes.Choose(NodeKind.Rock,true,true,HeldTool.Axe,0)==StrikeStyle.Hew&&Strikes.Choose(NodeKind.BerryBush,true,true,HeldTool.Axe,0)==StrikeStyle.Pluck,"Trees are chopped with the axe, rocks hewn with the pick and bushes picked by hand");
Check(Strikes.Choose(NodeKind.Palm,false,true,HeldTool.Pick,0)==StrikeStyle.Jab&&Strikes.Choose(NodeKind.Palm,false,true,HeldTool.Pick,1)==StrikeStyle.Cross&&Strikes.Choose(NodeKind.Rock,true,false,HeldTool.Axe,2)==StrikeStyle.Jab,"Without the right tool the survivor punches, left and right in turn");
Check(Strikes.Choose(null,true,true,HeldTool.Pick,0)==StrikeStyle.Hew&&Strikes.Choose(null,false,false,HeldTool.None,1)==StrikeStyle.Cross,"A swing at nothing uses the tool in hand");
Check(Strikes.Holding(StrikeStyle.Chop,HeldTool.Pick,true,true)==HeldTool.Axe&&Strikes.Holding(StrikeStyle.Pluck,HeldTool.Axe,true,true)==HeldTool.None&&Strikes.Holding(null,HeldTool.Pick,true,true)==HeldTool.Pick&&Strikes.Holding(null,HeldTool.Pick,true,false)==HeldTool.Axe&&Strikes.Holding(null,HeldTool.None,false,false)==HeldTool.None,"The hand holds the tool of the swing, else the last one used that is still in the bag");
{var swings=new SwingCycle();var chop=Strikes.Profile(StrikeStyle.Chop);
Check(swings.Ask(0),"The first swing starts at once");swings.Begin(StrikeStyle.Chop,0);
Check(!swings.Lands(chop.Impact-.01f)&&swings.Lands(chop.Impact)&&!swings.Lands(chop.Impact+.01f),"The blow lands once, at the moment of impact, not on the click");
Check(!swings.Ask(chop.Impact+.01f)&&!swings.QueuedReady(chop.Recover-.01f)&&swings.QueuedReady(chop.Recover),"A click during the swing is queued and starts when the arm comes back, not sooner");
swings.Begin(StrikeStyle.Chop,chop.Recover);int blows=0;for(float t=chop.Recover;t<chop.Recover+3;t+=.01f){if(swings.Lands(t))blows++;if(swings.Ask(t))swings.Begin(StrikeStyle.Chop,t);}
Check(blows>=4&&blows<=6,"Holding the button swings at the animation's pace: "+blows+" blows in three seconds");
swings.Begin(StrikeStyle.Jab,10);swings.Ask(10.05f);swings.Cancel();Check(!swings.Lands(11)&&!swings.QueuedReady(11),"Cancelling forgets the queued swing and the blow not yet landed");}

// ---------- Controls ----------
Check(Controls.Conflicts().Count==0,"No key has two meanings in one mode "+string.Join("; ",Controls.Conflicts()));
foreach(GameAction action in Enum.GetValues(typeof(GameAction)))Check(Controls.Get(action).Keys.Length>0&&Controls.Get(action).Modes!=0,"Action has a key: "+action);
Check(Controls.ActionOf(GameKey.Space,InputMode.Play)==GameAction.Jump&&Controls.ActionOf(GameKey.Space,InputMode.Build)==GameAction.Jump&&Controls.ActionOf(GameKey.Space,InputMode.Panel)==null,"Space jumps and does nothing else, in any mode");
Check(Controls.ActionOf(GameKey.E,InputMode.Play)==GameAction.Interact&&Controls.ActionOf(GameKey.E,InputMode.Build)==null&&Controls.ActionOf(GameKey.Mouse0,InputMode.Play)==GameAction.Primary&&Controls.ActionOf(GameKey.Mouse0,InputMode.Build)==GameAction.Place&&Controls.ActionOf(GameKey.Mouse1,InputMode.Build)==GameAction.CancelBuild,"E only uses things; the left button strikes or places and the right one leaves building");
Check(Controls.ActionOf(GameKey.Tab,InputMode.Play)==GameAction.OpenBag&&Controls.ActionOf(GameKey.I,InputMode.Build)==GameAction.OpenBag&&Controls.ActionOf(GameKey.Tab,InputMode.Panel)==GameAction.ClosePanel&&Controls.ActionOf(GameKey.Escape,InputMode.Panel)==GameAction.ClosePanel&&Controls.ActionOf(GameKey.Escape,InputMode.Play)==GameAction.Pause,"Tab and I open the bag and close it again; Esc closes a panel before it pauses");
Check(Controls.ActionOf(GameKey.LeftAlt,InputMode.Build)==GameAction.FreePlace&&Controls.ActionOf(GameKey.WheelDown,InputMode.Build)==GameAction.NextPiece&&Controls.ActionOf(GameKey.WheelDown,InputMode.Play)==GameAction.ZoomOut&&Controls.Get(GameAction.PickPiece).Keys.Length>=PieceCatalog.All.Length,"Alt places freely, the wheel steps through pieces while building, and every piece has a number key");
Check(Controls.ActionOf(GameKey.W,InputMode.Panel)==GameAction.PanelUp&&Controls.ActionOf(GameKey.B,InputMode.Panel)==null&&Controls.ActionOf(GameKey.F,InputMode.Panel)==null&&Controls.ActionOf(GameKey.Mouse0,InputMode.Panel)==null,"With a panel open the game's own keys do not leak through");
Check(Controls.Name(GameKey.Alpha0)=="0"&&Controls.Name(GameKey.LeftShift)=="Shift"&&Controls.Name(GameKey.E)=="E","Keys are named as they are printed on the keyboard");
Check(Controls.ActionOf(GameKey.M,InputMode.Play)==GameAction.OpenMap&&Controls.ActionOf(GameKey.M,InputMode.Build)==GameAction.OpenMap&&Controls.ActionOf(GameKey.M,InputMode.Map)==GameAction.CloseMap&&Controls.ActionOf(GameKey.Escape,InputMode.Map)==GameAction.CloseMap&&Controls.ActionOf(GameKey.W,InputMode.Map)==null,"M opens the map and closes it again, Esc closes it, and nothing else works while it is up");
Check(Controls.Still(InputMode.Map)&&Controls.Still(InputMode.Panel)&&!Controls.Still(InputMode.Play)&&!Controls.Still(InputMode.Build),"The survivor stands still while the map or a panel fills the screen");

// ---------- Quest progress ----------
{var opening=QuestProgress.Of(new SurvivalRules(new SaveData()));
Check(!opening.Finished&&opening.Step==QuestStep.Gather&&opening.Index==0&&opening.Total==QuestCatalog.Steps.Length&&opening.Needed==7&&opening.Count==2&&Near(opening.Share,2/7f),"A new journey is on step one, gathering, with its starting stone already counted");
var heaped=QuestProgress.Of(new SurvivalRules(With((Item.Sticks,30),(Item.Stone,1),(Item.Fibre,2))));
Check(heaped.Step==QuestStep.Gather&&heaped.Count==5,"Gathering counts each need only up to what it wants: a heap of sticks does not fill the stone's share");
var gathered=QuestProgress.Of(new SurvivalRules(With((Item.Sticks,2),(Item.Stone,2),(Item.Fibre,3))));
Check(gathered.Step==QuestStep.Rope&&gathered.Index==1&&gathered.Count==0&&gathered.Needed==1,"With the needs in the bag the quest moves on to the rope, counted 0 of 1");
var tooled=QuestProgress.Of(new SurvivalRules(With((Item.StoneAxe,1))));
Check(tooled.Step==QuestStep.Shelter&&tooled.Index==3&&tooled.Needed==Balance.ShelterWalls+Balance.ShelterRoofs&&tooled.Count==0,"A tool vouches for the steps before it: next comes the shelter, counted in pieces");
var walled=new SurvivalRules(Rich());walled.Bag.Add(Item.StoneAxe,1);
var floor=walled.TryPlace(BuildRules.Resolve(PieceKind.Foundation,Down(campX,campZ),walled.Structures));
var firstWall=walled.TryPlace(BuildRules.Resolve(PieceKind.Wall,At(campX+.1f,floor.y,campZ+.7f,0,-1,.3f),walled.Structures));
var walledProgress=QuestProgress.Of(walled);
Check(floor!=null&&firstWall!=null&&walledProgress.Step==QuestStep.Shelter&&walledProgress.Count==1&&Near(walledProgress.Share,1/3f),"One wall standing counts one piece of the shelter");
var done=new SaveData{won=true,quest=QuestCatalog.AllBits};
var finished=QuestProgress.Of(new SurvivalRules(done));
Check(finished.Finished&&finished.Index==finished.Total&&!finished.Counted,"Every step reached: the quest is finished");
var survive=new SaveData{quest=QuestCatalog.AllBits&~(1<<(int)QuestStep.Survive)};
var lastStep=QuestProgress.Of(new SurvivalRules(survive));
Check(lastStep.Step==QuestStep.Survive&&lastStep.Index==5&&!lastStep.Counted&&lastStep.Share==0,"Surviving the night is the last step and counts nothing");}

// ---------- Map ----------
{MapProjection.ToMap(-IslandShape.HalfSize,IslandShape.HalfSize,out float u0,out float v0);MapProjection.ToMap(IslandShape.HalfSize,-IslandShape.HalfSize,out float u1,out float v1);
Check(Near(u0,0)&&Near(v0,0)&&Near(u1,1)&&Near(v1,1),"The map runs from the north-west corner of the terrain to the south-east one");
MapProjection.ToMap(IslandShape.CampX,IslandShape.CampZ,out float cu,out float cv);MapProjection.ToWorld(cu,cv,out float cx,out float cz);
Check(Near(cx,IslandShape.CampX)&&Near(cz,IslandShape.CampZ)&&cv>.5f,"A place goes onto the map and back unchanged; the camp in the south lies below the middle");
Check(MapProjection.OnRoundMap(0,0,10,20,2,100,out float r1,out float d1)&&Near(r1,20)&&Near(d1,-40),"Something north-east of the viewer shows up and to the right on the minimap");
Check(!MapProjection.OnRoundMap(0,0,0,-500,2,80,out float r2,out float d2)&&Near(r2,0)&&Near(d2,80),"Something beyond the minimap's edge is pinned to its rim in the right direction");
Check(Near(MapProjection.Heading(-90),270)&&Near(MapProjection.Heading(450),90)&&Near(MapProjection.Heading(0),0),"Headings are always between 0 and 360");}

{var markers=new System.Collections.Generic.List<MapMarker>();
var camp=new SaveData{structures=new System.Collections.Generic.List<StructureRecord>{
    new StructureRecord{id=1,kind=(int)PieceKind.Campfire,x=10,y=1,z=20},
    new StructureRecord{id=2,kind=(int)PieceKind.Crate,x=12,y=1,z=21},
    new StructureRecord{id=3,kind=(int)PieceKind.Roof,x=30,y=3,z=30},
    new StructureRecord{id=4,kind=(int)PieceKind.Roof,x=32,y=3,z=30},
    new StructureRecord{id=5,kind=(int)PieceKind.Roof,x=-40,y=3,z=0},
    new StructureRecord{id=6,kind=(int)PieceKind.Wall,x=5,y=1,z=5}}};
var marked=new SurvivalRules(camp);MapMarkers.Collect(marked,markers);
Check(markers.Count==5&&markers[0].Kind==MarkerKind.Camp&&Near(markers[0].X,IslandShape.CampX),"The map marks the camp first, then fires, crates and shelters, and not plain walls");
var shelters=markers.FindAll(m=>m.Kind==MarkerKind.Shelter);
Check(shelters.Count==2&&Near(shelters[0].X,31)&&Near(shelters[0].Z,30)&&Near(shelters[1].X,-40),"Roof panels close together make one shelter, marked at their middle; a far roof is another shelter");
Check(markers.Exists(m=>m.Kind==MarkerKind.Fire&&Near(m.X,10))&&markers.Exists(m=>m.Kind==MarkerKind.Crate&&Near(m.Z,21)),"Every campfire and crate is marked where it stands");
Check(!MapMarkers.Goal(QuestProgress.Of(new SurvivalRules(new SaveData())),markers,out _,out _),"Gathering is done anywhere, so the map shows no goal for it");
Check(MapMarkers.Goal(QuestProgress.Of(new SurvivalRules(With((Item.StoneAxe,1)))),markers,out float gx,out float gz)&&Near(gx,IslandShape.CampX)&&Near(gz,IslandShape.CampZ),"Building the shelter is marked at the camp");
var night=new SaveData{quest=QuestCatalog.AllBits&~(1<<(int)QuestStep.Survive),structures=camp.structures};
Check(MapMarkers.Goal(QuestProgress.Of(new SurvivalRules(night)),markers,out float sx,out _)&&Near(sx,31),"Surviving the night is marked at the shelter");}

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
Console.WriteLine($"{checks} checks passed. Rules compiled outside Unity; Unity APIs, shader, input, scene, and device builds require Unity Editor validation.");
