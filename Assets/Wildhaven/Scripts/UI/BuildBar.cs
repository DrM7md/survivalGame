using UnityEngine.UIElements;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// The building menu along the foot of the screen: a card per piece with its number key, its
    /// picture, its name and its cost (each resource as its own picture and count, red while the
    /// bag lacks it); the chosen card is lit gold and raised. Above it, the title and the keys that
    /// act on a piece. Cards are buttons too, for the mouse and for touch.
    /// </summary>
    public sealed class BuildBar
    {
        readonly GameSession game;
        readonly IconAtlas icons;
        readonly Button[] cards=new Button[PieceCatalog.All.Length];
        // Per card, per cost entry: the count, so it can turn red.
        readonly Label[][] costs=new Label[PieceCatalog.All.Length][];
        VisualElement root,free;
        Label selectedName;

        public BuildBar(GameSession game,IconAtlas icons)
        {
            this.game=game;
            this.icons=icons;
        }

        public void Build(VisualElement parent)
        {
            root=UiKit.Element("build",parent);
            var header=UiKit.Line("build-header",root);
            var title=UiKit.Line("build-title",header);
            title.Add(new VectorIcon(Glyph.Hammer,"build-title-icon"));
            UiKit.Text(Loc.Get(TextId.BuildTouch),"build-title-label",title);
            selectedName=UiKit.Text("","build-selected",title);
            UiKit.Element("spacer",header);
            var keys=UiKit.Line("build-keys",header);
            KeyChip(keys,GameAction.Rotate,TextId.BuildRotate,game.RotatePiece);
            KeyChip(keys,GameAction.Dismantle,TextId.BuildDismantle,game.Dismantle);
            free=KeyChip(keys,GameAction.FreePlace,TextId.BuildFree,game.ToggleFreePlacement);
            KeyChip(keys,GameAction.CancelBuild,TextId.BuildExit,game.ToggleBuilding);

            var row=UiKit.Line("build-cards",root);
            var slots=Controls.Get(GameAction.PickPiece).Keys;
            for(int i=0;i<cards.Length;i++)
            {
                var definition=PieceCatalog.All[i];
                var card=UiKit.Button(()=>game.SelectPiece(definition.Kind),row,"piece-card");
                if(KeyCaps.Shown&&i<slots.Length)UiKit.Text(Controls.Name(slots[i]),"piece-key",card);
                var picture=UiKit.Element("piece-icon",card);
                picture.style.backgroundImage=icons.PieceImage(definition.Kind);
                UiKit.Text(Loc.Get(BuildTexts.Name(definition.Kind)),"piece-name",card);
                var cost=UiKit.Line("cost-row",card);
                costs[i]=new Label[definition.Cost.Length];
                for(int c=0;c<definition.Cost.Length;c++)
                {
                    var entry=UiKit.Line("cost",cost);
                    UiKit.Element("cost-icon",entry).style.backgroundImage=icons.ItemImage(definition.Cost[c].Item);
                    costs[i][c]=UiKit.Text(definition.Cost[c].Amount.ToString(),"cost-count",entry);
                }
                cards[i]=card;
            }
        }

        // The keys above the cards work as buttons too, which is how a touch screen reaches them.
        Button KeyChip(VisualElement parent,GameAction action,TextId text,System.Action press)
        {
            var chip=UiKit.Button(press,parent,"chip chip-button line");
            KeyCaps.Make(action,chip);
            UiKit.Text(ControlTexts.Words(text),"chip-label",chip);
            return chip;
        }

        public void Refresh(SurvivalRules rules,bool building)
        {
            UiKit.Display(root,building);
            if(!building)return;
            free.EnableInClassList("on",game.FreePlacement);
            for(int i=0;i<cards.Length;i++)
            {
                var definition=PieceCatalog.All[i];
                bool selected=game.SelectedPiece==definition.Kind;
                cards[i].EnableInClassList("selected",selected);
                cards[i].EnableInClassList("lacking",!rules.Bag.Has(definition.Cost));
                for(int c=0;c<definition.Cost.Length;c++)
                    costs[i][c].EnableInClassList("short",rules.Bag.Count(definition.Cost[c].Item)<definition.Cost[c].Amount);
                if(selected)UiKit.Show(selectedName,Loc.Get(BuildTexts.Name(definition.Kind)));
            }
        }
    }
}
