using System.Text;
using NUnit.Framework;
using UnityEngine;

public class JoinApprovalTests
{
    private static byte[] Payload(string name, string authId) =>
        Encoding.UTF8.GetBytes(JsonUtility.ToJson(new UserData { userName = name, userAuthId = authId }));

    private static bool NoneInUse(string authId) => false;

    [Test]
    public void Evaluate_ValidPayload_ApprovesWithIdentity()
    {
        var decision = JoinApproval.Evaluate(Payload("Ada", "auth-1"), NoneInUse);

        Assert.IsTrue(decision.Approved);
        Assert.AreEqual("Ada", decision.User.userName);
        Assert.AreEqual("auth-1", decision.User.userAuthId);
    }

    [Test]
    public void Evaluate_NullOrEmptyPayload_Rejects()
    {
        Assert.IsFalse(JoinApproval.Evaluate(null, NoneInUse).Approved);
        Assert.IsFalse(JoinApproval.Evaluate(new byte[0], NoneInUse).Approved);
    }

    [Test]
    public void Evaluate_OversizedPayload_Rejects()
    {
        var big = new byte[JoinApproval.MaxPayloadBytes + 1];

        Assert.IsFalse(JoinApproval.Evaluate(big, NoneInUse).Approved);
    }

    [Test]
    public void Evaluate_MalformedJson_Rejects()
    {
        var decision = JoinApproval.Evaluate(Encoding.UTF8.GetBytes("{not json"), NoneInUse);

        Assert.IsFalse(decision.Approved);
    }

    [Test]
    public void Evaluate_BlankOrOverlongAuthId_Rejects()
    {
        Assert.IsFalse(JoinApproval.Evaluate(Payload("Ada", null), NoneInUse).Approved);
        Assert.IsFalse(JoinApproval.Evaluate(Payload("Ada", "   "), NoneInUse).Approved);
        Assert.IsFalse(JoinApproval.Evaluate(Payload("Ada", new string('x', JoinApproval.MaxAuthIdLength + 1)), NoneInUse).Approved);
    }

    [Test]
    public void Evaluate_AuthIdInUse_RejectsWithoutReplacingTheOtherPlayer()
    {
        var decision = JoinApproval.Evaluate(Payload("Mallory", "auth-1"), id => id == "auth-1");

        Assert.IsFalse(decision.Approved);
        Assert.IsNull(decision.User);
    }

    [Test]
    public void Evaluate_AuthIdWithPadding_IsComparedTrimmed()
    {
        var decision = JoinApproval.Evaluate(Payload("Mallory", " auth-1 "), id => id == "auth-1");

        Assert.IsFalse(decision.Approved);
    }

    [Test]
    public void Evaluate_BlankName_UsesFallback()
    {
        Assert.AreEqual(JoinApproval.FallbackName, JoinApproval.Evaluate(Payload(null, "a"), NoneInUse).User.userName);
        Assert.AreEqual(JoinApproval.FallbackName, JoinApproval.Evaluate(Payload("  ", "a"), NoneInUse).User.userName);
    }

    [Test]
    public void Evaluate_LongName_FitsTheReplicatedNameField()
    {
        var ascii = JoinApproval.Evaluate(Payload(new string('a', 100), "a"), NoneInUse).User.userName;
        var wide = JoinApproval.Evaluate(Payload(new string('\u00e4', 100), "a"), NoneInUse).User.userName;

        Assert.LessOrEqual(Encoding.UTF8.GetByteCount(ascii), JoinApproval.MaxNameBytes);
        Assert.LessOrEqual(Encoding.UTF8.GetByteCount(wide), JoinApproval.MaxNameBytes);
        Assert.IsNotEmpty(wide);
    }
}
