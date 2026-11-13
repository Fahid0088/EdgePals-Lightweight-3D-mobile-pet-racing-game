using EdgePals.Data;

namespace EdgePals.UI
{
    /// <summary>What the player is setting up when they go through pet select.</summary>
    public enum RaceIntent
    {
        GrandPrix = 0,
        QuickRace = 1,
        Endless = 2
    }

    /// <summary>
    /// Home (P10): the chosen pet idles on its podium behind big icon buttons - Play (Grand
    /// Prix), Quick Race, Endless, Friends, Wardrobe, Stickers, Trophies, Settings - with the
    /// coin and star counters top-right. Friends is online multiplayer (P11), only once a
    /// parent has switched online play on; Stickers and Trophies (P12) open a friendly
    /// "coming soon" card, so no button is ever dead.
    /// </summary>
    public sealed class MainMenuScreen : MenuScreen
    {
        protected override void OnAttach()
        {
            Button("Buttons/Play", Play);
            Button("Buttons/QuickRace", QuickRace);
            Button("Buttons/Endless", Endless);
            Button("Buttons/Friends", Friends);
            Button("Buttons/Wardrobe", Wardrobe);
            Button("Buttons/Stickers", Stickers);
            Button("Buttons/Trophies", Trophies);
            Button("Buttons/Settings", Settings);
        }

        protected override void OnShow(object argument)
        {
            ShowPet();
        }

        protected override void OnResume()
        {
            ShowPet();
        }

        private void ShowPet()
        {
            PetDefinition pet = Ctx.Profile.SelectedPet;
            if (Ctx.Stage != null && pet != null)
            {
                Ctx.Stage.ShowHome(pet.PetId);
            }
        }

        public void Play()
        {
            Router.Push("petselect", RaceIntent.GrandPrix);
        }

        public void QuickRace()
        {
            Router.Push("petselect", RaceIntent.QuickRace);
        }

        public void Endless()
        {
            Router.Push("petselect", RaceIntent.Endless);
        }

        public void Wardrobe()
        {
            Router.Push("wardrobe");
        }

        public void Settings()
        {
            Router.Push("settings");
        }

        public void Friends()
        {
            if (!Ctx.Profile.OnlineAllowed)
            {
                // Online play is off until a parent switches it on in the parent area.
                Router.Push("message", new MessageRequest(T("net.parent.needed"), Ctx.Menu.parent));
                return;
            }

            Router.Push("online");
        }

        public void Stickers()
        {
            ComingSoon("menu.soon.stickers", Ctx.Menu.sticker);
        }

        public void Trophies()
        {
            ComingSoon("menu.soon.trophies", Ctx.Menu.trophy);
        }

        private void ComingSoon(string key, UnityEngine.Sprite icon)
        {
            Router.Push("message", new MessageRequest(T(key), icon));
        }
    }
}
