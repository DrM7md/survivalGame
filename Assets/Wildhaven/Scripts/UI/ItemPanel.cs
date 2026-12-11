using UnityEngine.UIElements;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// The panel that opens over the game with the bag on one side and, on the other, either the
    /// things that can be made by hand or the contents of a storage crate. A row is chosen with
    /// the panel keys, the mouse or a finger; using a recipe row makes it, using an item row
    /// moves its stack across. The panel only shows and asks: making and moving are done by the
    /// game through <see cref="GameSession"/>.
    /// </summary>
    public sealed class ItemPanel
    {
        const int NoCrate=-1;
        const int BagSide=0,OtherSide=1;

        readonly GameSession game;
        readonly Button[] bagRows=new Button[ItemCatalog.All.Length],crateRows=new Button[ItemCatalog.All.Length];
        readonly Button[] recipeRows=new Button[CraftCatalog.All.Length];
        VisualElement root,craftList,crateList;
        Label otherHeading,help;
        int crate=NoCrate,side=OtherSide,row;

        public bool IsOpen {get;private set;}
        bool Crafting=>crate==NoCrate;

        public ItemPanel(GameSession game)
        {
            this.game=game;
        }

        // ---------- Construction ----------

        /// <summary>Creates the panel's elements under a parent. Called again whenever the HUD is rebuilt; what was open stays open.</summary>
        public void Build(VisualElement parent)
        {
            root=GameHud.Element("panel",parent);
            var card=GameHud.Element("panel-card card",root);
            var columns=GameHud.Element("panel-columns",card);

            var bag=GameHud.Element("panel-column",columns);
            GameHud.Text(Loc.Get(TextId.PanelBag),"panel-heading",bag);
            for(int i=0;i<bagRows.Length;i++)bagRows[i]=Row(bag,BagSide,i);

            var other=GameHud.Element("panel-column",columns);
            otherHeading=GameHud.Text("","panel-heading",other);
            craftList=GameHud.Element("panel-list",other);
            for(int i=0;i<recipeRows.Length;i++)recipeRows[i]=Row(craftList,OtherSide,i);
            crateList=GameHud.Element("panel-list",other);
            for(int i=0;i<crateRows.Length;i++)crateRows[i]=Row(crateList,OtherSide,i);

            help=GameHud.Text("","panel-help",card);
            GameHud.Button(ControlTexts.Prompt(TextId.PanelClose,GameAction.ClosePanel),game.ClosePanel,card,"panel-close");
            Show();
        }

        Button Row(VisualElement parent,int rowSide,int index)
        {
            return GameHud.Button("",()=>{Choose(rowSide,index);Use(game.SingleHeld);},parent,"row");
        }

        // ---------- Opening and closing ----------

        public void OpenCrafting(){Open(NoCrate);}

        public void OpenCrate(int id){Open(id);}

        void Open(int crateId)
        {
            crate=crateId;
            IsOpen=true;
            side=OtherSide;
            row=0;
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
            root.style.display=IsOpen?DisplayStyle.Flex:DisplayStyle.None;
            if(!IsOpen)return;
            craftList.style.display=Crafting?DisplayStyle.Flex:DisplayStyle.None;
            crateList.style.display=Crafting?DisplayStyle.None:DisplayStyle.Flex;
            GameHud.Show(otherHeading,Loc.Get(Crafting?TextId.PanelCraft:TextId.PanelCrate));
            GameHud.Show(help,ControlTexts.Line(InputMode.Panel));
            help.style.display=UnityEngine.Application.isMobilePlatform?DisplayStyle.None:DisplayStyle.Flex;
            Refresh(game.Rules);
        }

        // ---------- Choosing and using ----------

        /// <summary>Moves the choice: x across the two sides, y down the rows.</summary>
        public void Step(int across,int down)
        {
            // Nothing on the bag side can be used while crafting, so the choice stays among the recipes.
            if(across!=0&&!Crafting)side=across>0!=Loc.RightToLeft?OtherSide:BagSide;
            int count=Rows(side).Length;
            row=((row+down)%count+count)%count;
            Mark();
        }

        void Choose(int rowSide,int index)
        {
            side=rowSide;
            row=index;
            Mark();
        }

        /// <summary>Makes the chosen recipe, or moves the chosen stack to the other side.</summary>
        /// <param name="single">Move one item instead of the whole stack.</param>
        public void Use(bool single)
        {
            if(!IsOpen)return;
            if(!Crafting)game.Transfer(crate,ItemCatalog.All[row].Item,side==BagSide,single);
            else if(side==OtherSide)game.Craft(CraftCatalog.All[row]);
            Refresh(game.Rules);
        }

        Button[] Rows(int rowSide){return rowSide==BagSide?bagRows:Crafting?recipeRows:crateRows;}

        // ---------- Showing the numbers ----------

        public void Refresh(SurvivalRules rules)
        {
            if(!IsOpen)return;
            var storage=Crafting?null:rules.Storage(crate);
            // The crate was taken down or never was one: nothing left to show.
            if(!Crafting&&storage==null){Close();return;}

            for(int i=0;i<bagRows.Length;i++)ShowStack(bagRows[i],rules.Bag,ItemCatalog.All[i].Item);
            if(storage!=null)
                for(int i=0;i<crateRows.Length;i++)ShowStack(crateRows[i],storage,ItemCatalog.All[i].Item);
            else
                for(int i=0;i<recipeRows.Length;i++)
                {
                    var recipe=CraftCatalog.All[i];
                    GameHud.Show(recipeRows[i],Loc.Get(ResourceTexts.Name(recipe.Result))+":   "+ResourceTexts.List(recipe.Cost));
                    recipeRows[i].EnableInClassList("empty",!rules.Bag.Has(recipe.Cost));
                }
            Mark();
        }

        static void ShowStack(Button button,Inventory holder,Item item)
        {
            int count=holder.Count(item);
            GameHud.Show(button,Loc.Get(ResourceTexts.Name(item))+"   "+count+"/"+holder.Limit(item));
            button.EnableInClassList("empty",count==0);
        }

        void Mark()
        {
            Mark(bagRows,BagSide);
            Mark(recipeRows,OtherSide);
            Mark(crateRows,OtherSide);
        }

        void Mark(Button[] rows,int rowSide)
        {
            for(int i=0;i<rows.Length;i++)rows[i].EnableInClassList("selected",side==rowSide&&row==i);
        }
    }
}
