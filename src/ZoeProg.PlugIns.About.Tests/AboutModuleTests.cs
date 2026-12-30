namespace ZoeProg.PlugIns.About.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Prism.Modularity;
using ZoeProg.PlugIns.About;
using ZoeProg.PlugIns.Home.ViewModels;

[TestClass]
public class AboutModuleTests
{
    [TestMethod]
    public void Constructor_CreatesModuleImplementingIModule()
    {
        var module = new AboutModule();

        Assert.IsInstanceOfType<IModule>(module);
    }

    [TestMethod]
    public void AboutViewModel_ExposesAboutMetadata()
    {
        var viewModel = new AboutViewModel();

        Assert.AreEqual("About", viewModel.Header);
        Assert.AreEqual("About", viewModel.Kind);
        Assert.AreEqual(typeof(AboutViewModel), viewModel.CommandParameter);
        Assert.IsFalse(string.IsNullOrWhiteSpace(viewModel.Description));
    }
}
