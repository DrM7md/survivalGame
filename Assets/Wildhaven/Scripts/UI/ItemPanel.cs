using UnityEngine.UIElements;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// The panel that opens over the game with the bag on one side and, on the other, either the
    /// things that can be made by hand (with the survival guide's checklist under them) or the
    /// contents of a storage crate. Items are tiles with their picture and count; recipes are
    /// cards that show each ingredient's picture and how much of it the bag holds. A tile or card
    /// is chosen with the panel keys, the mouse or a finger; using a recipe makes it, using a tile
    /// moves its stack across. The panel only shows and asks: making and moving are done by the
    /// game through <see cref="GameSession"/>.
    /// </summary>
    public sealed class ItemPanel
    {
        const int NoCrate=-1;
        const int BagSide=0,OtherSide=1;
        /// <summary>Tiles per row of a grid (see .slot-grid in the stylesheet).</summary>
        const int Columns=5;

        readonly GameSession game;
        readonly IconAtlas icons;
        readonly Button[] bagSlots=new Button[ItemCatalog.All.Length],crateSlots=new Button[ItemCatalog.All.Length];
        readonly Label[] bagCounts=new Label[ItemCatalog.All.Length],crateCounts=new Label[ItemCatalog.All.Length];
        readonly Button[] recipes=new Button[CraftCatalog.All.Length];
        readonly Label[][] ingredients=new Label[CraftCatalog.All.Length][];
        readonly VisualElement[] journal=new VisualElement[QuestCatalog.Steps.Length];
        VisualElement root,craftSide,crateSide;
        Label title,detail;
        int crate=NoCrate,side=OtherSide,index;

        public bool IsOpen {get;private set;}
        bool Crafting=>crate==NoCrate;

        public ItemPanel(GameSession game,IconAtlas icons)
        {
            this.game=game;
            this.icons=icons;
        }

        // ---------- Construction ----------

        /// <summary>Creates the panel's elements under a parent. Called again whenever the HUD is rebuilt; what was open stays open.</summary>
        public void Build(VisualElement parent)
        {
            root=UiKit.Element("overlay",parent);
            var card=UiKit.Element("items panel-card",root);

            var header=UiKit.Line("panel-header",card);
            header.Add(new VectorIcon(Glyph.Bag,"panel-header-icon"));
            title=UiKit.Text("","panel-title",header);
            UiKit.Element("spacer",header);
            var closer=UiKit.Button(game.ClosePanel,header,"chip chip-button line");
            KeyCaps.Make(GameAction.ClosePanel,closer);
            UiKit.Text(Loc.Get(TextId.ActClose),"chip-label",closer);

            var body=UiKit.Line("panel-body",card);
            var bag=UiKit.Element("panel-side",body);
            UiKit.Text(Loc.Get(TextId.PanelBag),"panel-heading",bag);
            Grid(bag,BagSide,bagSlots,bagCounts);
            detail=UiKit.Text("","slot-detail",bag);

            var other=UiKit.Element("panel-side",body);
            craftSide=UiKit.Element("panel-list",other);
            UiKit.Text(Loc.Get(TextId.PanelCraft),"panel-heading",craftSide);
            for(int i=0;i<recipes.Length;i++)recipes[i]=Recipe(craftSide,i);
            Journal(craftSide);
            crateSide=UiKit.Element("panel-list",other);
            UiKit.Text(Loc.Get(TextId.PanelCrate),"panel-heading",crateSide);
            Grid(crateSide,OtherSide,crateSlots,crateCounts);

            if(KeyCaps.Shown)
            {
                var keys=UiKit.Line("panel-keys",card);
                KeyCaps.Chip(GameAction.PanelUp,Loc.Get(TextId.ActRows),keys);
                KeyCaps.Chip(GameAction.PanelRight,Loc.Get(TextId.ActSides),keys);
                KeyCaps.Chip(GameAction.PanelUse,Loc.Get(TextId.ActUse),keys);
                KeyCaps.Chip(GameAction.PanelSingle,Loc.Get(TextId.ActSingle),keys);
            }
            Show();
        }

        void Grid(VisualElement parent,int gridSide,Button[] slots,Label[] counts)
        {
            var grid=UiKit.Line("slot-grid",parent);
            for(int i=0;i<slots.Length;i++)
            {
                int slot=i;
                var item=ItemCatalog.All[i].Item;
                var button=UiKit.Button(()=>{Choose(gridSide,slot);Use(game.SingleHeld);},grid,"slot");
                UiKit.Element("slot-picture",button).style.backgroundImage=icons.ItemImage(item);
                counts[i]=UiKit.Text("","slot-count",button);
                UiKit.Text(Loc.Get(ResourceTexts.Name(item)),"slot-name",button);
                slots[i]=button;
            }
        }

        Button Recipe(VisualElement parent,int number)
        {
            var recipe=CraftCatalog.All[number];
            var card=UiKit.Button(()=>{Choose(OtherSide,number);Use(false);},parent,"recipe line");
            UiKit.Element("recipe-picture",UiKit.Element("recipe-tile",card)).style.backgroundImage=icons.ItemImage(recipe.Result);
            var words=UiKit.Element("recipe-words",card);
            UiKit.Text(Loc.Get(ResourceTexts.Name(recipe.Result)),"recipe-name",words);
            var needs=UiKit.Line("recipe-needs",words);
            ingredients[number]=new Label[recipe.Cost.Length];
            for(int c=0;c<recipe.Cost.Length;c++)
            {
                var need=UiKit.Line("need",needs);
                UiKit.Element("need-picture",need).style.backgroundImage=icons.ItemImage(recipe.Cost[c].Item);
                ingredients[number][c]=UiKit.Text("","need-count",need);
            }
            var make=UiKit.Line("recipe-make",card);
            KeyCaps.Make(GameAction.PanelUse,make);
            UiKit.Text(Loc.Get(TextId.ActMake),"recipe-make-label",make);
            return card;
        }

        void Journal(VisualElement parent)
        {
            var list=UiKit.Element("journal",parent);
            var heading=UiKit.Line("journal-heading",list);
            heading.Add(new VectorIcon(Glyph.Book,"journal-icon"));
            UiKit.Text(Loc.Get(TextId.Guide),"journal-title",heading);
            for(int i=0;i<journal.Length;i++)
            {
                var row=UiKit.Line("journal-row",list);
                var mark=UiKit.Element("journal-mark",row);
                mark.Add(new VectorIcon(Glyph.Check,"journal-check"));
                UiKit.Text(QuestCard.Checklist(QuestCatalog.Steps[i]),"journal-text",row);
                journal[i]=row;
            }
        }

        // ---------- Opening and closing ----------

        public void OpenCrafting(){Open(NoCrate);}

        public void OpenCrate(int id){Open(id);}

        void Open(int crateId)
        {
            crate=crateId;
            IsOpen=true;
            side=Crafting?OtherSide:BagSide;
            index=0;
            Show();
        }

        public void Close()
        {
            IsOpen=false;
            crate=NoCrate;
            Show();
        }

        void Show()
        {
            UiKit.Display(root,IsOpen);
            if(!IsOpen)return;
            UiKit.Display(craftSide,Crafting);
            UiKit.Display(crateSide,!Crafting);
            UiKit.Show(title,Loc.Get(TextId.PanelBag)+" · "+Loc.Get(Crafting?TextId.PanelCraft:TextId.PanelCrate));
            Refresh(game.Rules);
        }

        // ---------- Choosing and using ----------

        /// <summary>Moves the choice: x across the screen (right is positive), y down the rows.</summary>
        public void Step(int across,int down)
        {
            if(Crafting)
            {
                // Nothing on the bag side can be used while crafting, so the choice stays among the recipes.
                side=OtherSide;
                index=Wrap(index+down,recipes.Length);
                Mark();
                return;
            }
            int count=ItemCatalog.All.Length;
            if(down!=0)index=Wrap(index+down*Columns,count);
            if(across!=0)
            {
                // Rows follow the reading direction, so in Arabic the first tile is on the right and
                // the bag is the right-hand grid.
                int step=Loc.RightToLeft?-across:across;
                int column=index%Columns+step;
                // The bag comes first in reading order, the crate after it.
                bool leavingTowardsOther=side==BagSide?column>=Columns:column<0;
                if(column>=0&&column<Columns)index+=step;
                else if(leavingTowardsOther)
                {
                    side=1-side;
                    index=index-index%Columns+(column<0?Columns-1:0);
                }
            }
            Mark();
        }

        static int Wrap(int value,int count){return ((value%count)+count)%count;}

        void Choose(int chosenSide,int chosen)
        {
            side=chosenSide;
            index=chosen;
            Mark();
        }

        /// <summary>Makes the chosen recipe, or moves the chosen stack to the other side.</summary>
        /// <param name="single">Move one item instead of the whole stack.</param>
        public void Use(bool single)
        {
            if(!IsOpen)return;
            if(!Crafting)game.Transfer(crate,ItemCatalog.All[index].Item,side==BagSide,single);
            else if(side==OtherSide)game.Craft(CraftCatalog.All[index]);
            Refresh(game.Rules);
        }

        // ---------- Showing the numbers ----------

        public void Refresh(SurvivalRules rules)
        {
            if(!IsOpen)return;
            var storage=Crafting?null:rules.Storage(crate);
            // The crate was taken down or never was one: nothing left to show.
            if(!Crafting&&storage==null){Close();return;}

            for(int i=0;i<bagSlots.Length;i++)ShowStack(bagSlots[i],bagCounts[i],rules.Bag,ItemCatalog.All[i].Item);
            if(storage!=null)
                for(int i=0;i<crateSlots.Length;i++)ShowStack(crateSlots[i],crateCounts[i],storage,ItemCatalog.All[i].Item);
            else
            {
                for(int i=0;i<recipes.Length;i++)
                {
                    var recipe=CraftCatalog.All[i];
                    recipes[i].EnableInClassList("lacking",!rules.Bag.Has(recipe.Cost));
                    for(int c=0;c<recipe.Cost.Length;c++)
                    {
                        int have=rules.Bag.Count(recipe.Cost[c].Item),need=recipe.Cost[c].Amount;
                        UiKit.Show(ingredients[i][c],have+"/"+need);
                        ingredients[i][c].EnableInClassList("short",have<need);
                    }
                }
                for(int i=0;i<journal.Length;i++)journal[i].EnableInClassList("done",rules.Reached(QuestCatalog.Steps[i]));
            }
            Mark();
        }

        static void ShowStack(Button slot,Label count,Inventory holder,Item item)
        {
            int amount=holder.Count(item);
            UiKit.Show(count,amount.ToString());
            slot.EnableInClassList("empty",amount==0);
            slot.EnableInClassList("full",amount>=holder.Limit(item));
        }

        void Mark()
        {
            Mark(bagSlots,BagSide);
            Mark(recipes,OtherSide);
            Mark(crateSlots,OtherSide);
            // The chosen tile is named under the bag with how much of it there is and how much fits.
            bool tile=side==BagSide||!Crafting;
            UiKit.Display(detail,tile);
            if(!tile)return;
            var holder=side==BagSide?game.Rules.Bag:game.Rules.Storage(crate);
            if(holder==null)return;
            var item=ItemCatalog.All[index].Item;
            UiKit.Show(detail,Loc.Get(ResourceTexts.Name(item))+"  "+holder.Count(item)+"/"+holder.Limit(item));
        }

        void Mark(Button[] rows,int rowSide)
        {
            bool live=rowSide==BagSide||(rows==recipes)==Crafting;
            for(int i=0;i<rows.Length;i++)rows[i].EnableInClassList("selected",live&&side==rowSide&&index==i);
        }
    }
}
