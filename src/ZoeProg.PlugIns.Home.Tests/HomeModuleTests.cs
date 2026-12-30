namespace ZoeProg.PlugIns.Home.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Prism.Modularity;
using ZoeProg.PlugIns.Home;
using ZoeProg.PlugIns.Home.ViewModels;

[TestClass]
public class HomeModuleTests
{
    [TestMethod]
    public void Constructor_CreatesModuleImplementingIModule()
    {
        var module = new HomeModule();

        Assert.IsInstanceOfType<IModule>(module);
    }

    [TestMethod]
    public void HomeViewModel_ExposesHomeMetadata()
    {
        var viewModel = new HomeViewModel();

        Assert.AreEqual("Home", viewModel.Header);
        Assert.AreEqual("Home", viewModel.Kind);
        Assert.AreEqual(typeof(HomeViewModel), viewModel.CommandParameter);
        Assert.IsFalse(string.IsNullOrWhiteSpace(viewModel.Description));
    }
}
