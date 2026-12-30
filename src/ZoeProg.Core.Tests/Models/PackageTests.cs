namespace ZoeProg.Core.Tests.Models;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using ZoeProg.Core.Data;

[TestClass]
public class PackageTests
{
    [TestMethod]
    public void HasIconUrl_WithIconUrl_ReturnsTrue()
    {
        var package = new Package { IconUrl = "https://example.com/icon.png" };

        Assert.IsTrue(package.HasIconUrl);
    }

    [TestMethod]
    public void HasIconUrl_WithWhitespaceIconUrl_ReturnsFalse()
    {
        var package = new Package { IconUrl = "   " };

        Assert.IsFalse(package.HasIconUrl);
    }

    [TestMethod]
    public void Package_InheritsInstalledPackageMetadata()
    {
        var package = new Package { Title = "Example", Version = "1.2.3" };

        Assert.AreEqual("Example", package.Title);
        Assert.AreEqual("1.2.3", package.Version);
    }
}
