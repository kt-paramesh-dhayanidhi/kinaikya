using FluentAssertions;
using KinAikya.Domain.Families;

namespace KinAikya.UnitTests.Families;

public class FamilyTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 4, 30, 0, DateTimeKind.Utc);
    private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void Create_makes_the_creator_the_only_member_as_FamilyAdmin()
    {
        var family = Family.Create("Sharma Family", UserId, Now);

        family.Id.Should().NotBeEmpty();
        family.Name.Should().Be("Sharma Family");
        family.CreatedByUserId.Should().Be(UserId);
        family.CreatedAtUtc.Should().Be(Now);

        var member = family.Members.Should().ContainSingle().Subject;
        member.Id.Should().NotBeEmpty();
        member.FamilyId.Should().Be(family.Id);
        member.UserId.Should().Be(UserId);
        member.Role.Should().Be(FamilyRole.FamilyAdmin);
        member.JoinedAtUtc.Should().Be(Now);
    }

    [Fact]
    public void Create_trims_the_name()
    {
        var family = Family.Create("  Sharma Family  ", UserId, Now);

        family.Name.Should().Be("Sharma Family");
    }

    [Fact]
    public void Create_accepts_a_name_of_exactly_100_characters_after_trimming()
    {
        var name = " " + new string('a', 100) + " ";

        var family = Family.Create(name, UserId, Now);

        family.Name.Should().HaveLength(100);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_a_blank_name(string name)
    {
        var act = () => Family.Create(name, UserId, Now);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_rejects_a_name_longer_than_100_characters()
    {
        var act = () => Family.Create(new string('a', 101), UserId, Now);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_rejects_an_empty_user_id()
    {
        var act = () => Family.Create("Sharma Family", Guid.Empty, Now);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Create_rejects_a_non_utc_timestamp(DateTimeKind kind)
    {
        var act = () => Family.Create("Sharma Family", UserId, DateTime.SpecifyKind(Now, kind));

        act.Should().Throw<ArgumentException>();
    }
}
