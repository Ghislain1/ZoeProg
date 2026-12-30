namespace ZoeProg.Tests.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ghis.PowershellLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ZoeProg.Core;
using ZoeProg.Core.Data;
using ZoeProg.Services;

[TestClass]
public class PackageRepositoryTests
{
    [TestMethod]
    public async Task GetListInstalledPackages_WithValidOutput_ParsesInstalledPackages()
    {
        var powerShellService = new FakePowershellService
        {
            Result =
            [
                "Name=\"Application One\",Version=\"1.2.3\"",
                string.Empty,
                "Name=\"Application Two\",Version=\"4.5\"",
            ],
        };
        var repository = new PackageRepository(powerShellService);

        var result = await repository.GetListInstalledPackages(CancellationToken.None);

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("Application One", result[0].Title);
        Assert.AreEqual("1.2.3", result[0].Version);
        Assert.AreEqual("Application Two", result[1].Title);
        Assert.AreEqual("4.5", result[1].Version);
        Assert.AreEqual(Cmds.ListInstalledPackCmd, powerShellService.LastCommand);
        Assert.AreEqual(1, powerShellService.CallCount);
    }

    [TestMethod]
    public async Task GetListInstalledPackages_WithEmptyOutput_ReturnsEmptyList()
    {
        var powerShellService = new FakePowershellService { Result = [] };
        var repository = new PackageRepository(powerShellService);

        var result = await repository.GetListInstalledPackages(CancellationToken.None);

        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task GetListInstalledPackages_WithInvalidOutput_ThrowsException()
    {
        var powerShellService = new FakePowershellService { Result = ["invalid output"] };
        var repository = new PackageRepository(powerShellService);

        var exception = await Assert.ThrowsAsync<Exception>(
            () => repository.GetListInstalledPackages(CancellationToken.None));

        Assert.AreEqual("Impossibe", exception.Message);
    }

    [TestMethod]
    public async Task GetListInstalledPackages_WithCancelledToken_ThrowsOperationCanceledException()
    {
        var powerShellService = new FakePowershellService();
        var repository = new PackageRepository(powerShellService);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => repository.GetListInstalledPackages(new CancellationToken(true)));

        Assert.AreEqual(0, powerShellService.CallCount);
    }

    [TestMethod]
    public async Task GetListInstalledPackages_WhenPowerShellFails_PropagatesException()
    {
        var expectedException = new InvalidOperationException("PowerShell failed");
        var powerShellService = new FakePowershellService { Exception = expectedException };
        var repository = new PackageRepository(powerShellService);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.GetListInstalledPackages(CancellationToken.None));

        Assert.AreSame(expectedException, exception);
    }

    [TestMethod]
    public void GetListAvailabePackages_ThrowsNotImplementedException()
    {
        var repository = new PackageRepository(new FakePowershellService());

        Assert.Throws<NotImplementedException>(
            () => repository.GetListAvailabePackages("folder", CancellationToken.None));
    }

    [TestMethod]
    public void GetListInstalledPackages_WithCancellationTokenSource_ThrowsNotImplementedException()
    {
        var repository = new PackageRepository(new FakePowershellService());

        Assert.Throws<NotImplementedException>(
            () => repository.GetListInstalledPackages(new CancellationTokenSource()));
    }

    private sealed class FakePowershellService : IPowershellService
    {
        public IReadOnlyList<string> Result { get; set; } = [];

        public Exception? Exception { get; set; }

        public int CallCount { get; private set; }

        public string? LastCommand { get; private set; }

        public Task<IEnumerable<string>> RunCommand(CancellationToken token, string cmd)
        {
            this.CallCount++;
            this.LastCommand = cmd;

            if (this.Exception is not null)
            {
                return Task.FromException<IEnumerable<string>>(this.Exception);
            }

            return Task.FromResult<IEnumerable<string>>(this.Result.ToArray());
        }

        public Task RunCommand(string name, Action<string> cmd)
        {
            return Task.CompletedTask;
        }

        public Task RunCommand(string name, Action<string> cmd, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
