/// World and player in one go for Tools/check_species.sh: Tools/unity.sh SpeciesCheck.Build "PLAYER BUILT"
public static class SpeciesCheck
{
    public static void Build()
    {
        WorldBuilder.Build();
        Builder.Mac();
    }
}
