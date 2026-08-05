using System.Net;
using OpenFolder.Core.Networking;

namespace OpenFolder.Core.Tests.Networking;

[TestClass]
public sealed class MdnsMessageTests
{
    private static readonly IPAddress Approved = IPAddress.Parse("192.168.1.20");

    [TestMethod]
    public void ParseQuestionReadsNameTypeAndTransactionId()
    {
        byte[] query = BuildQuery("aula.local", MdnsMessage.TypeA, 0x1234);

        MdnsQuestion? question = MdnsMessage.ParseQuestion(query);

        Assert.IsNotNull(question);
        Assert.AreEqual("aula.local", question.Name);
        Assert.AreEqual(MdnsMessage.TypeA, question.Type);
        Assert.AreEqual((ushort)0x1234, question.TransactionId);
    }

    [TestMethod]
    public void ParseQuestionLowercasesTheNameBecauseMdnsIsCaseInsensitive()
    {
        byte[] query = BuildQuery("CAMILO.Local", MdnsMessage.TypeA, 1);

        MdnsQuestion? question = MdnsMessage.ParseQuestion(query);

        Assert.IsNotNull(question);
        Assert.AreEqual("camilo.local", question.Name);
    }

    [TestMethod]
    public void ParseQuestionAcceptsAnyTypeQueries()
    {
        byte[] query = BuildQuery("aula.local", MdnsMessage.TypeAny, 7);

        MdnsQuestion? question = MdnsMessage.ParseQuestion(query);

        Assert.IsNotNull(question);
        Assert.AreEqual(MdnsMessage.TypeAny, question.Type);
    }

    [TestMethod]
    public void ParseQuestionIgnoresIncomingResponses()
    {
        byte[] response = BuildQuery("aula.local", MdnsMessage.TypeA, 1);
        response[2] = 0x84;

        Assert.IsNull(MdnsMessage.ParseQuestion(response));
    }

    [TestMethod]
    public void ParseQuestionIgnoresDatagramWithoutQuestions()
    {
        byte[] query = BuildQuery("aula.local", MdnsMessage.TypeA, 1);
        query[4] = 0;
        query[5] = 0;

        Assert.IsNull(MdnsMessage.ParseQuestion(query));
    }

    [TestMethod]
    public void ParseQuestionIgnoresDatagramShorterThanHeader()
    {
        Assert.IsNull(MdnsMessage.ParseQuestion(new byte[11]));
    }

    [TestMethod]
    public void ParseQuestionIgnoresTruncatedQuestionSection()
    {
        byte[] query = BuildQuery("aula.local", MdnsMessage.TypeA, 1);
        byte[] truncated = query[..^3];

        Assert.IsNull(MdnsMessage.ParseQuestion(truncated));
    }

    [TestMethod]
    public void ParseQuestionIgnoresLabelLengthBeyondTheDatagram()
    {
        byte[] query = BuildQuery("aula.local", MdnsMessage.TypeA, 1);
        query[12] = 200;

        Assert.IsNull(MdnsMessage.ParseQuestion(query));
    }

    [TestMethod]
    public void ParseQuestionIgnoresCompressionPointerInQuestion()
    {
        byte[] query = BuildQuery("aula.local", MdnsMessage.TypeA, 1);
        query[12] = 0xC0;

        Assert.IsNull(MdnsMessage.ParseQuestion(query));
    }

    [TestMethod]
    public void BuildAnswerForLegacyQueryEchoesIdentifierAndQuestion()
    {
        byte[] query = BuildQuery("aula.local", MdnsMessage.TypeA, 0xBEEF);
        MdnsQuestion question = MdnsMessage.ParseQuestion(query)!;

        byte[] answer = MdnsMessage.BuildAnswer(
            question,
            Approved,
            MdnsResponseMode.Unicast);

        Assert.AreEqual(0xBE, answer[0]);
        Assert.AreEqual(0xEF, answer[1]);
        Assert.AreEqual(0x84, answer[2]);
        Assert.AreEqual(0x00, answer[3]);
        Assert.AreEqual(1, ReadUInt16(answer, 4), "la respuesta legacy repite la pregunta");
        Assert.AreEqual(1, ReadUInt16(answer, 6));
        CollectionAssert.AreEqual(
            question.QuestionSection,
            answer[12..(12 + question.QuestionSection.Length)]);
    }

    [TestMethod]
    public void BuildAnswerForLegacyQueryUsesShortTtlWithoutCacheFlush()
    {
        byte[] query = BuildQuery("aula.local", MdnsMessage.TypeA, 1);
        MdnsQuestion question = MdnsMessage.ParseQuestion(query)!;

        byte[] answer = MdnsMessage.BuildAnswer(
            question,
            Approved,
            MdnsResponseMode.Unicast);
        AnswerRecord record = ReadAnswer(answer, 12 + question.QuestionSection.Length);

        Assert.AreEqual("aula.local", record.Name);
        Assert.AreEqual(MdnsMessage.TypeA, record.Type);
        Assert.AreEqual(0x0001, record.Class, "sin bit cache-flush");
        Assert.AreEqual(10u, record.Ttl);
        Assert.AreEqual(Approved, record.Address);
    }

    [TestMethod]
    public void BuildAnswerForMulticastQueryOmitsQuestionAndSetsCacheFlush()
    {
        byte[] query = BuildQuery("aula.local", MdnsMessage.TypeA, 0xBEEF);
        MdnsQuestion question = MdnsMessage.ParseQuestion(query)!;

        byte[] answer = MdnsMessage.BuildAnswer(
            question,
            Approved,
            MdnsResponseMode.Multicast);
        AnswerRecord record = ReadAnswer(answer, 12);

        Assert.AreEqual(0, ReadUInt16(answer, 0), "la respuesta multicast no repite el identificador");
        Assert.AreEqual(0, ReadUInt16(answer, 4), "ni la pregunta");
        Assert.AreEqual(1, ReadUInt16(answer, 6));
        Assert.AreEqual(0x8001, record.Class);
        Assert.AreEqual(120u, record.Ttl);
        Assert.AreEqual(Approved, record.Address);
    }

    [TestMethod]
    public void BuildAnswerRejectsNonIpv4Address()
    {
        byte[] query = BuildQuery("aula.local", MdnsMessage.TypeA, 1);
        MdnsQuestion question = MdnsMessage.ParseQuestion(query)!;

        Assert.ThrowsExactly<ArgumentException>(() => MdnsMessage.BuildAnswer(
            question,
            IPAddress.IPv6Loopback,
            MdnsResponseMode.Multicast));
    }

    private static byte[] BuildQuery(string name, ushort type, ushort transactionId)
    {
        List<byte> packet =
        [
            (byte)(transactionId >> 8),
            (byte)(transactionId & 0xFF),
            0x00,
            0x00,
            0x00,
            0x01,
            0x00,
            0x00,
            0x00,
            0x00,
            0x00,
            0x00,
        ];

        foreach (string label in name.Split('.'))
        {
            packet.Add((byte)label.Length);
            packet.AddRange(System.Text.Encoding.ASCII.GetBytes(label));
        }

        packet.Add(0);
        packet.Add((byte)(type >> 8));
        packet.Add((byte)(type & 0xFF));
        packet.Add(0x00);
        packet.Add(0x01);
        return [.. packet];
    }

    private static ushort ReadUInt16(byte[] buffer, int offset) =>
        (ushort)((buffer[offset] << 8) | buffer[offset + 1]);

    private static AnswerRecord ReadAnswer(byte[] answer, int offset)
    {
        List<string> labels = [];
        int index = offset;
        while (answer[index] != 0)
        {
            int length = answer[index];
            labels.Add(System.Text.Encoding.ASCII.GetString(answer, index + 1, length));
            index += 1 + length;
        }

        index++;
        ushort type = ReadUInt16(answer, index);
        ushort recordClass = ReadUInt16(answer, index + 2);
        uint ttl = (uint)((answer[index + 4] << 24)
            | (answer[index + 5] << 16)
            | (answer[index + 6] << 8)
            | answer[index + 7]);
        ushort dataLength = ReadUInt16(answer, index + 8);
        var address = new IPAddress(answer[(index + 10)..(index + 10 + dataLength)]);
        return new AnswerRecord(
            string.Join('.', labels),
            type,
            recordClass,
            ttl,
            address);
    }

    private sealed record AnswerRecord(
        string Name,
        ushort Type,
        ushort Class,
        uint Ttl,
        IPAddress Address);
}
