namespace WackyTown.Game
{
    // The towns a joyride can start in, in the order the start list shows them (FrontEnd). The car is put in the chosen town when the drive
    // begins (TownView.GoTo), by the same moves as the drive keys V, B, M, J and K. Wacky Town is where a drive begins anyway.
    public static class JoyrideStarts
    {
        public enum Start { WackyTown, EastValley, PineFalls, SkylinePass, ChristmasTown, FrightlightHollow }

        public static readonly Start[] All =
        {
            Start.WackyTown, Start.EastValley, Start.PineFalls, Start.SkylinePass, Start.ChristmasTown, Start.FrightlightHollow,
        };

        // The town's name, as the card shows it.
        public static string Name(Start s)
        {
            switch (s)
            {
                case Start.EastValley: return "East Valley";
                case Start.PineFalls: return "Pine Falls";
                case Start.SkylinePass: return "Skyline Pass";
                case Start.ChristmasTown: return "Christmas Town";
                case Start.FrightlightHollow: return "Frightlight Hollow";
                default: return "Wacky Town";
            }
        }

        // The card's line under the name: what the way there is.
        public static string Blurb(Start s)
        {
            switch (s)
            {
                case Start.EastValley: return "Out to the valley, then on to Sunset Cove.";
                case Start.PineFalls: return "West over the pass to Pine Falls.";
                case Start.SkylinePass: return "North over the pass to Summit City.";
                case Start.ChristmasTown: return "North along the highway to the market.";
                case Start.FrightlightHollow: return "Past the market turn, into the ghostly Hollow.";
                default: return "Fluffington itself, where every drive begins.";
            }
        }

        // The card's last line: which road it is on.
        public static string Meta(Start s)
        {
            switch (s)
            {
                case Start.EastValley: return "East road";
                case Start.PineFalls: return "West road";
                case Start.SkylinePass: return "North road, over the pass";
                case Start.ChristmasTown: return "North highway";
                case Start.FrightlightHollow: return "Far north, with the ghosts";
                default: return "Free roam";
            }
        }
    }
}
