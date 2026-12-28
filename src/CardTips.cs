namespace Scar;

internal static class CardTips
{
    public static IEnumerable<IHoverTip> Basics() =>
        [HoverTipFactory.FromCard<NeedleStrike>(), HoverTipFactory.FromCard<Defend>(), HoverTipFactory.Static(StaticHoverTip.Block)];
}
