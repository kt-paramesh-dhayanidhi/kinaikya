using FluentAssertions;
using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;
using static KinAikya.IntegrationTests.Statements.StatementTestData;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>
/// BR-02 field extraction (date, narration, debit/credit, amount, balance), exercised through the registered SBI CSV parser
/// (the only layout implemented today). Signed paise: credit positive, debit negative (ParsedTransaction, spec AC-2).
/// </summary>
public sealed class SbiCsvStatementParserTests
{
    private static ParsedTransaction ParseSingle(string row) =>
        RegisteredParsers.ParseAccepted(Issuer.Sbi, StatementFileFormat.Csv, SbiCsv(row)).Should().ContainSingle().Subject;

    private static ParseOutcome Parse(params string[] rows) =>
        RegisteredParsers.Parse(Issuer.Sbi, StatementFileFormat.Csv, SbiCsv(rows));

    [Fact] // protects against: a BR-02 field being dropped or read from the wrong column
    public void Parse_ValidDebitRow_ExtractsDateNarrationAmountAndBalance()
    {
        var row = ParseSingle(SbiRow("4 Sep 2026", "DEBIT CARD PURCHASE POS-TEST MART BENGALURU",
            debit: "2,845.00", credit: "", balance: "2,41,755.00"));

        row.Date.Should().Be(new DateOnly(2026, 9, 4));
        row.Narration.Should().Be("DEBIT CARD PURCHASE POS-TEST MART BENGALURU");
        row.AmountPaise.Should().Be(-284500);
        row.BalancePaise.Should().Be(24175500);
    }

    [Fact] // protects against: credits being stored as debits (income counted as spend)
    public void Parse_ValidCreditRow_ExtractsDirectionAsCredit()
    {
        var row = ParseSingle(SbiRow("1 Sep 2026", "NEFT*HDFC0000001*N000000000001*TEST EMPLOYER-SALARY SEP 2026",
            debit: "", credit: "1,20,000.00", balance: "3,05,000.00"));

        row.AmountPaise.Should().Be(12000000);
    }

    [Fact] // protects against: debits losing their sign (spend counted as income)
    public void Parse_DebitRow_DirectionIsDebitNotCredit()
    {
        var row = ParseSingle(SbiRow("2 Sep 2026", "UPI/DR/100000000001/TEST PAYEE/HDFC/payee@okhdfcbank",
            debit: "28,000.00", credit: "", balance: "2,77,000.00"));

        row.AmountPaise.Should().BeNegative().And.Be(-2800000);
    }

    [Theory] // protects against: lakh grouping (1,23,456.78) being misread, truncated or rounded
    [InlineData("1,23,456.78", "", 12345678)]
    [InlineData("", "1,23,456.78", -12345678)]
    public void Parse_AmountWithLakhGrouping_ExtractsExactPaise(string credit, string debit, long expectedPaise)
    {
        var row = ParseSingle(SbiRow("3 Sep 2026", "TEST NARRATION", debit: debit, credit: credit, balance: "5,00,000.00"));

        row.AmountPaise.Should().Be(expectedPaise);
    }

    [Theory] // protects against: floating-point conversion dropping or rounding a single paisa
    [InlineData("0.01", "", 1)]
    [InlineData("", "0.01", -1)]
    public void Parse_AmountWithSinglePaise_ExtractsExactPaiseWithoutRounding(string credit, string debit, long expectedPaise)
    {
        var row = ParseSingle(SbiRow("3 Sep 2026", "INT CREDIT", debit: debit, credit: credit, balance: "100.01"));

        row.AmountPaise.Should().Be(expectedPaise);
    }

    [Fact] // protects against: more than two decimals being silently rounded instead of rejecting the file (paise rounding)
    public void Parse_AmountWithThreeDecimals_RejectsFileInsteadOfRounding()
    {
        var outcome = Parse(SbiRow("3 Sep 2026", "TEST NARRATION", debit: "10.005", credit: "", balance: "100.00"));

        outcome.IsRejected.Should().BeTrue();
        outcome.Rows.Should().BeEmpty();
    }

    [Fact] // protects against: the running balance being dropped or misread at crore scale (1,00,00,000.05)
    public void Parse_RowWithBalance_ExtractsBalanceInPaise()
    {
        var row = ParseSingle(SbiRow("5 Sep 2026", "TEST NARRATION", debit: "", credit: "100.00", balance: "1,00,00,000.05"));

        row.BalancePaise.Should().Be(1000000005);
    }

    [Fact] // protects against: a zero balance being treated as "no balance" (0 is a real value, null means absent)
    public void Parse_RowWithZeroBalance_ExtractsZeroNotNull()
    {
        var row = ParseSingle(SbiRow("5 Sep 2026", "TEST NARRATION", debit: "100.00", credit: "", balance: "0.00"));

        row.BalancePaise.Should().Be(0);
    }

    [Fact] // protects against: rejecting a row only because the optional balance is missing (human decision 4)
    public void Parse_RowWithoutBalance_ExtractsRowWithNoBalance()
    {
        var row = ParseSingle(SbiRow("6 Sep 2026", "TEST NARRATION", debit: "500.00", credit: "", balance: ""));

        row.BalancePaise.Should().BeNull();
        row.AmountPaise.Should().Be(-50000);
    }

    [Theory] // protects against: zero-amount rows being dropped or rejected (human decision 6: extracted as they are)
    [InlineData("0.00", "")]
    [InlineData("", "0.00")]
    public void Parse_ZeroAmountRow_ExtractsRowWithZeroAmount(string debit, string credit)
    {
        var row = ParseSingle(SbiRow("7 Sep 2026", "TEST ZERO AMOUNT REVERSAL", debit: debit, credit: credit, balance: "1,000.00"));

        row.AmountPaise.Should().Be(0);
        row.Narration.Should().Be("TEST ZERO AMOUNT REVERSAL");
    }

    [Fact] // protects against: a comma inside a quoted narration splitting the row and shifting the amount columns
    public void Parse_NarrationWithInternalCommasOrSpaces_ExtractsNarrationIntact()
    {
        const string narration = "UPI/DR/100000000002/TEST STORES, MG ROAD, BENGALURU/HDFC/store@okhdfcbank";

        var row = ParseSingle(SbiRow("8 Sep 2026", narration, debit: "1,250.50", credit: "", balance: "10,000.00"));

        row.Narration.Should().Be(narration);
        row.AmountPaise.Should().Be(-125050);
        row.BalancePaise.Should().Be(1000000);
    }
}
