namespace Game.Meta
{
    /// <summary>
    /// Who sees the first-play guide (finger, spotlight and ghost ball over the slingshot): a brand-new player, on level 1,
    /// until their first shot. A returning player replaying level 1 from the room map never does.
    /// </summary>
    public static class FirstPlayCoach
    {
        public static bool IsDue(SaveData save, int levelIndex) => !save.coachDone && save.levelIndex == 0 && levelIndex == 0;
    }
}
