namespace ZoeProg.Infrastructure.Tests;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class InfrastructureContractTests
{
    [TestMethod]
    public void IPowershellService_CanBeImplemented()
    {
        IPowershellService service = new StubPowershellService();

        Assert.IsInstanceOfType<IPowershellService>(service);
    }

    [TestMethod]
    public void IAuthChannelFactory_StoresCredentials()
    {
        IAuthChannelFactory factory = new StubAuthChannelFactory
        {
            Username = "user",
            Password = "password",
        };

        Assert.AreEqual("user", factory.Username);
        Assert.AreEqual("password", factory.Password);
    }

    private sealed class StubPowershellService : IPowershellService
    {
        public Task RunCommand(CancellationToken none, string cmd)
        {
            return Task.CompletedTask;
        }

        public Task RunCommand(string namee, Action<string> cmd)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class StubAuthChannelFactory : IAuthChannelFactory
    {
        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }
}
