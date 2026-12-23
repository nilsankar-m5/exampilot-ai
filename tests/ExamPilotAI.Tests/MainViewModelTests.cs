using ExamPilotAI.ViewModels;
using Xunit;

namespace ExamPilotAI.Tests;

public sealed class MainViewModelTests
{
    [Fact]
    public void NavigationStartsOnHomeAndUpdatesSelection()
    {
        var viewModel = new MainViewModel();
        Assert.True(viewModel.IsHome);

        viewModel.NavigateCommand.Execute(viewModel.Subjects);
        Assert.Same(viewModel.Subjects, viewModel.SelectedPage);
        Assert.False(viewModel.IsHome);

        viewModel.NavigateCommand.Execute(viewModel.AiConnection);
        Assert.Same(viewModel.AiConnection, viewModel.SelectedPage);

        viewModel.NavigateCommand.Execute(viewModel.Pages[0]);
        Assert.True(viewModel.IsHome);
    }

    [Fact]
    public void SidebarTogglePreservesNavigationSelection()
    {
        var viewModel = new MainViewModel();
        viewModel.NavigateCommand.Execute(viewModel.Subjects);
        Assert.True(viewModel.IsSidebarExpanded);

        viewModel.ToggleSidebarCommand.Execute(null);
        Assert.False(viewModel.IsSidebarExpanded);
        Assert.Same(viewModel.Subjects, viewModel.SelectedPage);

        viewModel.ToggleSidebarCommand.Execute(null);
        Assert.True(viewModel.IsSidebarExpanded);
    }
}
