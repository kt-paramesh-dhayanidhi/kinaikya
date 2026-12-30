using FluentAssertions;
using KinAikya.Domain.Statements;
using static KinAikya.IntegrationTests.Statements.RegisteredParsers;
using static KinAikya.IntegrationTests.Statements.StatementTestData;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>
/// BR-02 "handle each issuer's layout". Layouts come only from samples/statements/README.md and the synthetic sample files.
/// Every test reaches the parser through the registered IStatementParser port, so a missing issuer fails at runtime with
/// "no IStatementParser ... is registered".
/// </summary>
public sealed class StatementParserLayoutTests
{
    // ---------------- Each issuer's layout: every BR-02 field ----------------

    [Fact] // protects against: SBI column order (separate Debit/Credit, lakh commas, "1 Sep 2026") regressing
    public void Parse_SbiLayout_ExtractsAllFields()
    {
        var rows = ParseAccepted(Issuer.Sbi, StatementFileFormat.Csv, SbiCsv(
            SbiRow("1 Sep 2026", "NEFT*HDFC0000001*N000000000001*TEST EMPLOYER-SALARY SEP 2026", "", "1,20,000.00", "3,05,000.00"),
            SbiRow("2 Sep 2026", "UPI/DR/100000000001/TEST PAYEE/HDFC/payee@okhdfcbank", "28,000.00", "", "2,77,000.00")));

        rows.Select(Fields).Should().Equal(
            (new DateOnly(2026, 9, 1), "NEFT*HDFC0000001*N000000000001*TEST EMPLOYER-SALARY SEP 2026", 12000000L, (long?)30500000L),
            (new DateOnly(2026, 9, 2), "UPI/DR/100000000001/TEST PAYEE/HDFC/payee@okhdfcbank", -2800000L, (long?)27700000L));
    }

    [Fact] // protects against: HDFC savings (dd/MM/yy, Withdrawal/Deposit columns, no commas) not being handled
    public void Parse_HdfcLayout_ExtractsAllFields()
    {
        var rows = ParseAccepted(Issuer.Hdfc, StatementFileFormat.Csv, HdfcCsv(
            HdfcRow("02/09/26", "UPI-TEST GROCER-grocer@hdfcbank-HDFC-100000000003-UPI", "1980.00", "", "138020.00"),
            HdfcRow("05/09/26", "NEFT CR-SBIN0000001-TEST REMITTER-N000000000004", "", "25000.00", "163020.00")));

        rows.Select(Fields).Should().Equal(
            (new DateOnly(2026, 9, 2), "UPI-TEST GROCER-grocer@hdfcbank-HDFC-100000000003-UPI", -198000L, (long?)13802000L),
            (new DateOnly(2026, 9, 5), "NEFT CR-SBIN0000001-TEST REMITTER-N000000000004", 2500000L, (long?)16302000L));
    }

    [Fact] // protects against: ICICI savings (S No. first, dd/MM/yyyy, "0.0" on the unused side) not being handled
    public void Parse_IciciLayout_ExtractsAllFields()
    {
        var rows = ParseAccepted(Issuer.Icici, StatementFileFormat.Csv, IciciCsv(
            IciciRow(1, "01/09/2026", "NEFT-N000000000005-TEST EMPLOYER SALARY SEP-ICIC0000007", "0.0", "55000.00", "79000.00"),
            IciciRow(2, "02/09/2026", "UPI/food@icici/food/ICIC/100000000006", "410.00", "0.0", "78590.00")));

        rows.Select(Fields).Should().Equal(
            (new DateOnly(2026, 9, 1), "NEFT-N000000000005-TEST EMPLOYER SALARY SEP-ICIC0000007", 5500000L, (long?)7900000L),
            (new DateOnly(2026, 9, 2), "UPI/food@icici/food/ICIC/100000000006", -41000L, (long?)7859000L));
    }

    [Fact] // protects against: Axis XLSX (5 preamble rows, DR/CR/BAL numeric cells, dd-MM-yyyy text dates) not being handled
    public void Parse_AxisLayout_ExtractsAllFields()
    {
        var rows = ParseAccepted(Issuer.Axis, StatementFileFormat.Excel, AxisXlsx(
            new AxisRow(1, "01-09-2026", "NEFT/N000000000007/TEST PENSION SEP/UTIB0000003", Dr: null, Cr: "32000", Bal: "117000"),
            new AxisRow(2, "11-09-2026", "UPI/P2M/100000000008/TEST PHARMACY/pharmacy@okaxis", Dr: "2200", Cr: null, Bal: "114800")));

        rows.Select(Fields).Should().Equal(
            (new DateOnly(2026, 9, 1), "NEFT/N000000000007/TEST PENSION SEP/UTIB0000003", 3200000L, (long?)11700000L),
            (new DateOnly(2026, 9, 11), "UPI/P2M/100000000008/TEST PHARMACY/pharmacy@okaxis", -220000L, (long?)11480000L));
    }

    [Fact] // protects against: the in-code XLSX builder hiding a real-file problem; checks the committed sample's first and last rows
    public void Parse_AxisSampleWorkbook_ExtractsFirstAndLastRowsFromLabels()
    {
        var rows = ParseAccepted(Issuer.Axis, StatementFileFormat.Excel, AxisSampleXlsx());

        // Expected values from samples/statements/labels.csv (axis_savings.xlsx rows 1 and 11; 11 rows) and the sheet's BAL cell.
        rows.Should().HaveCount(11);
        (rows[0].Date, rows[0].Narration, rows[0].AmountPaise, rows[0].BalancePaise)
            .Should().Be((new DateOnly(2026, 9, 1), "NEFT/N212891989423109/EPFO PENSION SEP/UTIB0000003", 3200000L, (long?)11700000L));
        (rows[^1].Date, rows[^1].Narration, rows[^1].AmountPaise)
            .Should().Be((new DateOnly(2026, 9, 30), "INT.PD:SB", 145000L));
    }

    [Fact] // protects against: a numeric Excel cell such as 0.29 going through double and coming out as 28 paise
    public void Parse_AxisNumericCellWithPaise_ExtractsExactPaise()
    {
        var rows = ParseAccepted(Issuer.Axis, StatementFileFormat.Excel, AxisXlsx(
            new AxisRow(1, "28-09-2026", "SMS ALERT CHRG", Dr: "0.29", Cr: null, Bal: "1180.1")));

        rows.Select(Fields).Should().Equal((new DateOnly(2026, 9, 28), "SMS ALERT CHRG", -29L, (long?)118010L));
    }

    [Fact] // protects against: DBS (5 columns, "10 Sep 2026", lakh commas) not being handled
    public void Parse_DbsLayout_ExtractsAllFields()
    {
        var rows = ParseAccepted(Issuer.Dbs, StatementFileFormat.Csv, DbsCsv(
            DbsRow("10 Sep 2026", "UPI/100000000009/TEST SENDER", "", "2,000.00", "5,000.00"),
            DbsRow("12 Sep 2026", "UPI/100000000010/TEST CANTEEN", "120.00", "", "4,880.00")));

        rows.Select(Fields).Should().Equal(
            (new DateOnly(2026, 9, 10), "UPI/100000000009/TEST SENDER", 200000L, (long?)500000L),
            (new DateOnly(2026, 9, 12), "UPI/100000000010/TEST CANTEEN", -12000L, (long?)488000L));
    }

    [Fact] // protects against: HDFC credit card CSV (one Amount column, no balance) not being handled alongside HDFC savings
    public void Parse_HdfcCreditCardLayout_ExtractsAllFields()
    {
        var rows = ParseAccepted(Issuer.Hdfc, StatementFileFormat.Csv, HdfcCardCsv(
            HdfcCardRow("02/09/2026", "TEST ONLINE STORE BANGALORE", "3,299.00"),
            HdfcCardRow("25/09/2026", "IGST-CI @18%", "74.16")));

        rows.Select(Fields).Should().Equal(
            (new DateOnly(2026, 9, 2), "TEST ONLINE STORE BANGALORE", -329900L, (long?)null),
            (new DateOnly(2026, 9, 25), "IGST-CI @18%", -7416L, (long?)null));
    }

    // ---------------- Direction from columns and suffixes ----------------

    [Theory] // protects against: picking direction from the wrong column, or treating ICICI's "0.0" as a populated side
    [InlineData("hdfc-withdrawal", -198000L)]
    [InlineData("hdfc-deposit", 2500000L)]
    [InlineData("icici-withdrawal", -41000L)]
    [InlineData("icici-deposit", 5500000L)]
    public void Parse_SeparateDebitCreditColumns_ExtractsDirectionFromPopulatedColumn(string scenario, long expectedPaise)
    {
        var (issuer, file) = scenario switch
        {
            "hdfc-withdrawal" => (Issuer.Hdfc, HdfcCsv(HdfcRow("02/09/26", "TEST", "1980.00", "", "1000.00"))),
            "hdfc-deposit" => (Issuer.Hdfc, HdfcCsv(HdfcRow("02/09/26", "TEST", "", "25000.00", "1000.00"))),
            "icici-withdrawal" => (Issuer.Icici, IciciCsv(IciciRow(1, "02/09/2026", "TEST", "410.00", "0.0", "1000.00"))),
            "icici-deposit" => (Issuer.Icici, IciciCsv(IciciRow(1, "02/09/2026", "TEST", "0.0", "55000.00", "1000.00"))),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
        };

        var row = ParseAccepted(issuer, StatementFileFormat.Csv, file).Should().ContainSingle().Subject;

        row.AmountPaise.Should().Be(expectedPaise);
    }

    [Theory] // protects against: a card payment/refund with a "Cr"/"CR" suffix being read as spend, or the suffix breaking the amount
    [InlineData("hdfc", "14,200.00 Cr", 1420000L)]
    [InlineData("icici", "9,800.00 CR", 980000L)]
    public void Parse_SingleAmountColumnWithCrSuffix_ExtractsCredit(string card, string amount, long expectedPaise)
    {
        var (issuer, file) = card == "hdfc"
            ? (Issuer.Hdfc, HdfcCardCsv(HdfcCardRow("09/09/2026", "PAYMENT RECEIVED - THANK YOU", amount)))
            : (Issuer.Icici, IciciCardCsv(IciciCardRow("10/09/2026", "PAYMENT RECEIVED THANK YOU", amount)));

        var row = ParseAccepted(issuer, StatementFileFormat.Csv, file).Should().ContainSingle().Subject;

        row.AmountPaise.Should().Be(expectedPaise);
    }

    // No issuer layout in samples/statements/README.md uses a "Dr" suffix (card debits carry no suffix), so the
    // requested "...WithDrSuffix_ExtractsDebit" test is replaced by the documented case: no suffix on a card row means a debit.
    [Theory] // protects against: an unsuffixed card purchase being read as a credit
    [InlineData("hdfc", "3,299.00", -329900L)]
    [InlineData("icici", "420.00", -42000L)]
    public void Parse_SingleAmountColumnWithoutSuffix_ExtractsDebit(string card, string amount, long expectedPaise)
    {
        var (issuer, file) = card == "hdfc"
            ? (Issuer.Hdfc, HdfcCardCsv(HdfcCardRow("02/09/2026", "TEST ONLINE STORE BANGALORE", amount)))
            : (Issuer.Icici, IciciCardCsv(IciciCardRow("11/09/2026", "TEST CAFE BENGALURU", amount)));

        var row = ParseAccepted(issuer, StatementFileFormat.Csv, file).Should().ContainSingle().Subject;

        row.AmountPaise.Should().Be(expectedPaise);
    }

    // ---------------- Date formats ----------------
    // Day 02 / month 09 is used on purpose: reading it month-first would give 9 Feb, a wrong-but-valid date.

    [Fact] // protects against: 2-digit years (HDFC "02/09/26") landing in 1926 or day/month being swapped
    public void Parse_DateDdMmYy_ExtractsCorrectDate()
    {
        var row = ParseAccepted(Issuer.Hdfc, StatementFileFormat.Csv,
            HdfcCsv(HdfcRow("02/09/26", "TEST", "100.00", "", "1000.00"))).Should().ContainSingle().Subject;

        row.Date.Should().Be(new DateOnly(2026, 9, 2));
    }

    [Fact] // protects against: ICICI "02/09/2026" being read month-first
    public void Parse_DateDdMmYyyy_ExtractsCorrectDate()
    {
        var row = ParseAccepted(Issuer.Icici, StatementFileFormat.Csv,
            IciciCsv(IciciRow(1, "02/09/2026", "TEST", "100.00", "0.0", "1000.00"))).Should().ContainSingle().Subject;

        row.Date.Should().Be(new DateOnly(2026, 9, 2));
    }

    [Fact] // protects against: Axis dash dates ("02-09-2026") being read month-first or rejected
    public void Parse_DateDdDashMmDashYyyy_ExtractsCorrectDate()
    {
        var row = ParseAccepted(Issuer.Axis, StatementFileFormat.Excel,
            AxisXlsx(new AxisRow(1, "02-09-2026", "TEST", Dr: "100", Cr: null, Bal: "1000"))).Should().ContainSingle().Subject;

        row.Date.Should().Be(new DateOnly(2026, 9, 2));
    }

    // The skill lists "DD-MMM-YYYY" but no issuer in samples/statements/README.md prints that form; SBI and DBS print
    // "d MMM yyyy" (space separated). This test covers the documented form only; DD-MMM-YYYY is reported as a gap.
    [Theory] // protects against: month-name dates ("2 Sep 2026") on SBI and DBS being misread
    [InlineData(Issuer.Sbi)]
    [InlineData(Issuer.Dbs)]
    public void Parse_DateDMmmYyyy_ExtractsCorrectDate(Issuer issuer)
    {
        var file = issuer == Issuer.Sbi
            ? SbiCsv(SbiRow("2 Sep 2026", "TEST", "100.00", "", "1,000.00"))
            : DbsCsv(DbsRow("2 Sep 2026", "TEST", "100.00", "", "1,000.00"));

        var row = ParseAccepted(issuer, StatementFileFormat.Csv, file).Should().ContainSingle().Subject;

        row.Date.Should().Be(new DateOnly(2026, 9, 2));
    }

    [Fact] // protects against: the HDFC card row "01/10/2026 00:35" (IST, just after midnight) being shifted to 30 Sep via UTC
    public void Parse_HdfcCardDateWithTimeAfterIstMidnight_ExtractsIstCalendarDate()
    {
        var row = ParseAccepted(Issuer.Hdfc, StatementFileFormat.Csv,
            HdfcCardCsv(HdfcCardRow("01/10/2026 00:35", "TEST STREAMING MUMBAI", "649.00"))).Should().ContainSingle().Subject;

        row.Date.Should().Be(new DateOnly(2026, 10, 1));
        row.AmountPaise.Should().Be(-64900);
    }

    // ---------------- Wrong layout for the chosen issuer ----------------

    [Theory] // protects against: a parser silently importing another issuer's file with shifted columns
    [InlineData(Issuer.Sbi, "hdfc")]
    [InlineData(Issuer.Sbi, "icici")]
    [InlineData(Issuer.Sbi, "dbs")]
    [InlineData(Issuer.Sbi, "hdfc-card")]
    [InlineData(Issuer.Dbs, "sbi")]
    [InlineData(Issuer.Hdfc, "sbi")]
    [InlineData(Issuer.Icici, "hdfc")]
    public void Parse_OtherIssuersLayout_ReturnsRejected(Issuer parserIssuer, string fileLayout)
    {
        const string narration = "TEST LAYOUT NARRATION";
        var file = fileLayout switch
        {
            "sbi" => SbiCsv(SbiRow("2 Sep 2026", narration, "100.00", "", "1,000.00")),
            "hdfc" => HdfcCsv(HdfcRow("02/09/26", narration, "100.00", "", "1000.00")),
            "icici" => IciciCsv(IciciRow(1, "02/09/2026", narration, "100.00", "0.0", "1000.00")),
            "dbs" => DbsCsv(DbsRow("2 Sep 2026", narration, "100.00", "", "1,000.00")),
            "hdfc-card" => HdfcCardCsv(HdfcCardRow("02/09/2026", narration, "100.00")),
            _ => throw new ArgumentOutOfRangeException(nameof(fileLayout)),
        };

        var outcome = Parse(parserIssuer, StatementFileFormat.Csv, file);

        outcome.IsRejected.Should().BeTrue();
        outcome.Rows.Should().BeEmpty();
        outcome.RejectReason.Should().NotContain(narration, "reject reasons must not leak narration text (spec AC-3, ADR 0002)");
    }
}
