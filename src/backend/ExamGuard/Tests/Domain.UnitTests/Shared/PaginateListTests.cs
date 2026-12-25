using Domain.Shared;
using FluentAssertions;

namespace Domain.UnitTests.Shared;

public class PaginateListTests
{
    [Theory]
    [InlineData(1, 10, 10, false, false)]
    [InlineData(1, 10, 11, true, false)]
    [InlineData(2, 10, 20, false, true)]
    [InlineData(2, 10, 21, true, true)]
    public void CreateAsync_ComputesNavigationFlagsCorrectly(int page, int pageSize, int totalCount, bool expectedNext, bool expectedPrev)
    {
        var list = PaginateList<int>.CreateAsync([1, 2], totalCount, page, pageSize);

        list.Page.Should().Be(page);
        list.PageSize.Should().Be(pageSize);
        list.TotalCount.Should().Be(totalCount);
        list.Items.Should().Equal(1, 2);
        list.ThereIsNextPage.Should().Be(expectedNext);
        list.ThereIsPreviousPage.Should().Be(expectedPrev);
    }
}
