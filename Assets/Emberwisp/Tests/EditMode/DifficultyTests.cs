using NUnit.Framework;

public class DifficultyTests
{
    [Test]
    public void StartsAtBaseValues()
    {
        Assert.AreEqual(Difficulty.StartSpeed, Difficulty.Speed(0), 1e-4f);
        Assert.AreEqual(Difficulty.StartGap, Difficulty.Gap(0), 1e-4f);
    }

    [Test]
    public void GetsHarderWithScore()
    {
        Assert.Greater(Difficulty.Speed(10), Difficulty.Speed(0));
        Assert.Less(Difficulty.Gap(10), Difficulty.Gap(0));
    }

    [Test]
    public void StaysWithinLimits()
    {
        Assert.AreEqual(Difficulty.MaxSpeed, Difficulty.Speed(10000), 1e-4f);
        Assert.AreEqual(Difficulty.MinGap, Difficulty.Gap(10000), 1e-4f);
        Assert.AreEqual(Difficulty.StartSpeed, Difficulty.Speed(-5), 1e-4f);
    }
}
