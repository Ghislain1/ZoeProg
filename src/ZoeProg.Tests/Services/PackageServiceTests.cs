namespace ZoeProg.Tests.Services;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ZoeProg.Core.Data;
using ZoeProg.Services;

[TestClass]
public class PackageServiceTests
{
    [TestMethod]
    public async Task Install_WithPackageVersion_ThrowsNotImplementedException()
    {
        var service = new PackageRepository.PackageService();

        await Assert.ThrowsAsync<NotImplementedException>(
            () => service.Install(new PackageVersion()));
    }

    [TestMethod]
    public async Task Install_WithPackageAndCallback_ThrowsNotImplementedException()
    {
        var service = new PackageRepository.PackageService();

        await Assert.ThrowsAsync<NotImplementedException>(
            () => service.Install(new Package(), _ => { }, CancellationToken.None));
    }

    [TestMethod]
    public async Task Uninstall_WithPackageVersion_ThrowsNotImplementedException()
    {
        var service = new PackageRepository.PackageService();

        await Assert.ThrowsAsync<NotImplementedException>(
            () => service.Uninstall(new PackageVersion()));
    }

    [TestMethod]
    public async Task UnInstall_WithPackageAndCallback_ThrowsNotImplementedException()
    {
        var service = new PackageRepository.PackageService();

        await Assert.ThrowsAsync<NotImplementedException>(
            () => service.UnInstall(new Package(), _ => { }, CancellationToken.None));
    }
}
