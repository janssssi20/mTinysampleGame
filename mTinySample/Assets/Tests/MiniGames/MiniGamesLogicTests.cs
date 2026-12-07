using NUnit.Framework;
using UnityEngine;

public class DrawPathTests
{
    private static DrawState Run(DrawState s, params DrawBlock[] blocks)
    {
        foreach (DrawBlock b in blocks) DrawPath.Steps(b, s, out s);
        return s;
    }

    [Test]
    public void Shapes_EndWhereTheyStarted()
    {
        var start = new DrawState(new Vector2(500f, 400f), 90f, true);
        foreach (DrawBlock b in new[] { DrawBlock.Square, DrawBlock.Hexagon, DrawBlock.Star, DrawBlock.Circle,
                                        DrawBlock.Rectangle, DrawBlock.Parallelogram, DrawBlock.Trapezoid })
        {
            DrawState end = Run(start, b);
            Assert.Less(Vector2.Distance(end.position, start.position), 0.5f, b + " should close up");
            Assert.AreEqual(90f, end.heading, 0.5f, b + " should face the same way after");
        }
    }

    [Test]
    public void StartFlag_ComesFirst_ThenTheOtherBlocks()
    {
        var program = new System.Collections.Generic.List<DrawBlock>();
        Assert.IsFalse(DrawPath.CanAdd(program, DrawBlock.Line), "nothing before the start flag");
        Assert.IsTrue(DrawPath.CanAdd(program, DrawBlock.Start));
        program.Add(DrawBlock.Start);
        Assert.IsTrue(DrawPath.HasStarted(program));
        Assert.IsTrue(DrawPath.CanAdd(program, DrawBlock.PenDown));
        Assert.IsFalse(DrawPath.CanAdd(program, DrawBlock.Start), "only one start flag");
        DrawPath.Steps(DrawBlock.Start, new DrawState(Vector2.zero, 90f, false), out DrawState after);
        Assert.AreEqual(Vector2.zero, after.position, "the start flag doesn't move mTiny");
    }

    [Test]
    public void Line_GoesForwardTheRightLength()
    {
        DrawState end = Run(new DrawState(Vector2.zero, 0f, true), DrawBlock.Line);
        Assert.AreEqual(DrawPath.Line, end.position.x, 0.01f);
        Assert.AreEqual(0f, end.position.y, 0.01f);
    }

    [Test]
    public void Turns_ChangeHeadingOnly()
    {
        DrawState end = Run(new DrawState(Vector2.zero, 90f, false), DrawBlock.TurnRight);
        Assert.AreEqual(0f, end.heading, 0.01f, "turn right from facing up = facing right");
        Assert.AreEqual(Vector2.zero, end.position);
        end = Run(new DrawState(Vector2.zero, 90f, false), DrawBlock.TurnLeft);
        Assert.AreEqual(180f, end.heading, 0.01f);
    }

    [Test]
    public void PenUp_DrawsNothing_PenDown_Draws()
    {
        var steps = DrawPath.Steps(DrawBlock.Line, new DrawState(Vector2.zero, 0f, false), out _);
        Assert.IsTrue(steps.TrueForAll(s => !s.draws));
        steps = DrawPath.Steps(DrawBlock.Line, new DrawState(Vector2.zero, 0f, true), out _);
        Assert.IsTrue(steps.TrueForAll(s => s.draws));
        DrawPath.Steps(DrawBlock.PenDown, new DrawState(Vector2.zero, 0f, false), out DrawState after);
        Assert.IsTrue(after.penDown);
    }

    [Test]
    public void Diagonal_EndsDownRight_FacingTheSameWay()
    {
        DrawState end = Run(new DrawState(Vector2.zero, 0f, true), DrawBlock.Diagonal);
        Assert.Greater(end.position.x, 0f);
        Assert.Less(end.position.y, 0f, "turns right (clockwise) first");
        Assert.AreEqual(0f, end.heading, 0.01f);
    }
}

public class GolfRulesTests
{
    [Test]
    public void ThreeSeconds_IsTheLongestDrive()
    {
        Vector2 end = GolfRules.EndPoint(Vector2.zero, 0f, 10f);
        Assert.AreEqual(GolfRules.Speed * 3f, end.x, 0.01f);
    }

    [Test]
    public void StoppingOnTheCard_Wins_DrivingPast_DoesNot()
    {
        var card = new Vector2(800f, 0f);
        float need = GolfRules.NeedSeconds(Vector2.zero, card);
        Assert.AreEqual(GolfVerdict.Made, GolfRules.Judge(Vector2.zero, GolfRules.EndPoint(Vector2.zero, 0f, need), card, 0f, false));
        Assert.AreEqual(GolfVerdict.TooFar, GolfRules.Judge(Vector2.zero, GolfRules.EndPoint(Vector2.zero, 0f, need + 1f), card, 0f, false));
        Assert.AreEqual(GolfVerdict.TooShort, GolfRules.Judge(Vector2.zero, GolfRules.EndPoint(Vector2.zero, 0f, need - 1f), card, 0f, false));
    }

    [Test]
    public void WrongDirection_IsAnAimMiss_EdgeIsABonk()
    {
        var card = new Vector2(800f, 0f);
        Vector2 end = GolfRules.EndPoint(Vector2.zero, 60f, 2f);
        Assert.AreEqual(GolfVerdict.Aim, GolfRules.Judge(Vector2.zero, end, card, 60f, false));
        Assert.AreEqual(GolfVerdict.Edge, GolfRules.Judge(Vector2.zero, end, card, 60f, true));
    }

    [Test]
    public void FinishIsAlwaysReachable_AndInsideTheField()
    {
        var rng = new System.Random(3);
        var area = new Rect(0f, 0f, 1920f, 900f);
        var start = new Vector2(300f, 450f);
        for (int i = 0; i < 200; i++)
        {
            Vector2 p = GolfRules.RandomFinish(rng, start, area);
            Assert.IsTrue(area.Contains(p));
            Assert.LessOrEqual(GolfRules.NeedSeconds(start, p), GolfRules.MaxSeconds);
        }
    }
}

public class PianoSynthTests
{
    [Test]
    public void Keys_AreTwoOctavesFromF()
    {
        Assert.AreEqual(14, PianoSynth.WhiteLetters.Length);
        Assert.AreEqual(10, PianoSynth.BlackAfterWhite.Length);
        Assert.AreEqual(PianoSynth.LowestF * 2f, PianoSynth.Frequency(12), 0.01f, "an octave doubles the pitch");
    }

    [Test]
    public void EveryVoice_MakesCleanSound()
    {
        foreach (PianoVoice v in System.Enum.GetValues(typeof(PianoVoice)))
        {
            float[] s = PianoSynth.Make(v, PianoSynth.Frequency(9));
            Assert.AreEqual(Mathf.CeilToInt(PianoSynth.Seconds(v) * PianoSynth.SampleRate), s.Length, v + " length");
            float peak = 0f;
            foreach (float x in s)
            {
                Assert.IsFalse(float.IsNaN(x) || float.IsInfinity(x), v + " has a bad sample");
                peak = Mathf.Max(peak, Mathf.Abs(x));
            }
            Assert.LessOrEqual(peak, 0.9001f, v + " clips");
            Assert.Greater(peak, 0.5f, v + " is too quiet");
            Assert.AreEqual(0f, s[s.Length - 1], 0.0001f, v + " should end silent (no click)");
        }
    }
}
