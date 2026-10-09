namespace EdgePals.UI
{
    /// <summary>
    /// The parent area (P10), reached only through the adult gate: switch online play on or
    /// off (off until a parent opts in), read how the game treats privacy, and reset all
    /// progress (with a confirm). Online play itself arrives in P11; the switch is already
    /// honoured by the profile.
    /// </summary>
    public sealed class ParentAreaScreen : MenuScreen
    {
        private HudButton _online;

        protected override void OnAttach()
        {
            _online = Button("Online", ToggleOnline);
            Button("Reset", AskReset);
            Button("Back", () => Router.Back());
        }

        protected override void OnShow(object argument)
        {
            Refresh();
        }

        protected override void OnResume()
        {
            Refresh();
        }

        public void ToggleOnline()
        {
            Ctx.Profile.OnlineAllowed = !Ctx.Profile.OnlineAllowed;
            Refresh();
        }

        public void AskReset()
        {
            Router.Push("confirm", new ConfirmRequest("menu.parent.reset.ask", Ctx.Menu.parent, ResetProgress));
        }

        private void ResetProgress()
        {
            Ctx.Profile.ResetProgress();
            Refresh();
        }

        private void Refresh()
        {
            SetLabel(_online, T(Ctx.Profile.OnlineAllowed ? "menu.parent.online.on" : "menu.parent.online.off"));
        }
    }
}
