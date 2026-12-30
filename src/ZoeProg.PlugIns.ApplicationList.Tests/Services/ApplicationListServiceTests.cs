namespace ZoeProg.PlugIns.ApplicationList.Tests.Services;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using ZoeProg.PlugIns.ApplicationList.Services;

[TestClass]
public class ApplicationListServiceTests
{
    [TestMethod]
    public void Constructor_CreatesServiceImplementingInterface()
    {
        var service = new ApplicationListService();

        Assert.IsInstanceOfType<IApplicationListService>(service);
    }
}
