using Meitou.Simulation.Movement;

namespace Apprenticeship.Tests;

public class DemonstrationsTests
{
    [Theory]
    [InlineData(CharacterTask.Operate, true, "cooking stove", null, false, "cooking stove")]
    [InlineData(CharacterTask.Operate, true, null, null, false, Demonstrations.Swinging)]
    [InlineData(CharacterTask.Idle, false, null, "drill", false, "drill")]
    [InlineData(CharacterTask.Build, false, null, null, false, Demonstrations.Kneeling)]
    [InlineData(CharacterTask.DeliverMaterials, false, null, null, false, Demonstrations.Kneeling)]
    [InlineData(CharacterTask.Treat, false, null, null, true, Demonstrations.Kneeling)]
    [InlineData(CharacterTask.Treat, false, null, null, false, null)]
    [InlineData(CharacterTask.Dismantle, false, null, null, false, Demonstrations.Swinging)]
    [InlineData(CharacterTask.Idle, false, null, null, false, null)]
    public void The_teacher_plays_what_the_learners_work_plays(CharacterTask task, bool operating, string? operateClip, string? actionClip,
        bool kneels, string? expected) =>
        Assert.Equal(expected, Demonstrations.Clip(task, operating, operateClip, actionClip, kneels));

    [Fact]
    public void This_Meitou_can_play_a_clip() => Assert.True(Demonstrations.CanPlay);
}
