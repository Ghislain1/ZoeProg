namespace ZoeProg.PlugIns.Audit.Tests.Services;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ZoeProg.Infrastructure;
using ZoeProg.PlugIns.Audit.Services;

[TestClass]
public class ProcessProviderTests
{
    [TestMethod]
    public void Constructor_WithNullPowerShellService_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ProcessProvider(null!));
    }

    [TestMethod]
    public void GetProcessList_ThrowsNotImplementedException()
    {
        var provider = new ProcessProvider(new FakePowershellService());

        Assert.Throws<NotImplementedException>(() => provider.GetProcessList());
    }

    [TestMethod]
    public async Task GetProcessListAsync_RunsProcessQueryAndReturnsEmptyList()
    {
        var powerShellService = new FakePowershellService();
        var provider = new ProcessProvider(powerShellService);

        var result = await provider.GetProcessListAsync();

        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
        Assert.AreEqual(1, powerShellService.Calls.Count);
        Assert.AreEqual(CancellationToken.None, powerShellService.Calls[0].Token);
        Assert.AreEqual("Get-Process | Select-Object -Property *  ", powerShellService.Calls[0].Command);
    }

    [TestMethod]
    public async Task GetProcessListAsync_WhenPowerShellFails_PropagatesException()
    {
        var expectedException = new InvalidOperationException("PowerShell failed");
        var powerShellService = new FakePowershellService { Exception = expectedException };
        var provider = new ProcessProvider(powerShellService);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => provider.GetProcessListAsync());

        Assert.AreSame(expectedException, exception);
    }

    private sealed class FakePowershellService : IPowershellService
    {
        public List<(CancellationToken Token, string Command)> Calls { get; } = [];

        public Exception? Exception { get; set; }

        public Task RunCommand(CancellationToken none, string cmd)
        {
            this.Calls.Add((none, cmd));

            if (this.Exception is not null)
            {
                return Task.FromException(this.Exception);
            }

            return Task.CompletedTask;
        }

        public Task RunCommand(string name, Action<string> cmd)
        {
            return Task.CompletedTask;
        }
    }
}
