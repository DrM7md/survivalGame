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
SaveData Rich(){return With((Item.Wood,40),(Item.Sticks,40),(Item.Stone,30),(Item.Fibre,40),(Item.Leaves,40));}
float campX=IslandShape.CampX,campZ=IslandShape.CampZ,campY=IslandShape.CampHeight;
// Aims straight down at a spot on the ground, standing right next to it.
BuildAim Down(float x,float z,float yaw=0,int turns=0){return new BuildAim{X=x,Y=IslandShape.Height(x,z),Z=z,DirectionY=-1,Yaw=yaw,Turns=turns,BuilderX=x,BuilderZ=z-1};}
BuildAim At(float x,float y,float z,float dx,float dy,float dz){float l=MathF.Sqrt(dx*dx+dy*dy+dz*dz);return new BuildAim{X=x,Y=y,Z=z,DirectionX=dx/l,DirectionY=dy/l,DirectionZ=dz/l,BuilderX=x,BuilderZ=z};}
bool Near(float a,float b){return MathF.Abs(a-b)<.01f;}

// ---------- Items and gathering ----------
var gatherer=new SurvivalRules(Blank());var gained=new System.Collections.Generic.List<ItemAmount>();
Check(gatherer.TryHarvest(1,NodeKind.Pine,gained)==HarvestOutcome.Gathered&&gatherer.Bag.Count(Item.Wood)==2&&gatherer.Bag.Count(Item.Sticks)==1&&gatherer.TotalWood==2&&gained.Count==2,"A pine gives logs and sticks and counts towards the wood goal");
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
Check(builder.TryDismantle(thatch.id,back)==DismantleOutcome.Done&&back.Count==3&&builder.Bag.Count(Item.Leaves)==leavesBefore+3&&!builder.HasShelter,"Dismantling returns half the cost");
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
var sanitized=new SurvivalRules(new SaveData{totalWood=-8,health=float.NaN,hunger=float.PositiveInfinity,x=float.NaN,minutes=-1,items=null,
    structures=new System.Collections.Generic.List<StructureRecord>{new StructureRecord{id=1,kind=99},new StructureRecord{id=2,kind=3,on=40,y=3},new StructureRecord{id=3,kind=0,x=float.NaN},new StructureRecord{id=4,kind=1},new StructureRecord{id=4,kind=1},new StructureRecord{id=5,kind=3,on=4,y=2.4f},new StructureRecord{id=6,kind=3,on=6}}});
Check(sanitized.TotalWood==0&&sanitized.Health==100&&sanitized.Hunger==85&&sanitized.Minutes==0&&sanitized.Bag.Count(Item.Wood)==0,"Invalid numeric save data is sanitized");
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
Check(sanitized.Capture(1,2,3).version==2,"Save schema is explicitly versioned");
bool rejected=false;try{new SurvivalRules(new SaveData{version=99});}catch(ArgumentException){rejected=true;}Check(rejected,"Unknown save versions are rejected");
{var persisted=new SaveData();var before=new SurvivalRules(persisted);before.Bag.Add(Item.Wood,30);before.Bag.Add(Item.Fibre,9);before.Bag.Add(Item.Sticks,9);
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
