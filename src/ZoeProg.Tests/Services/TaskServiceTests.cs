namespace ZoeProg.Tests.Services;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ZoeProg.Services;

[TestClass]
public class TaskServiceTests
{
    [TestMethod]
    public async Task StartNew_WithFunction_ReturnsFunctionResult()
    {
        var service = new TaskService();

        var result = await service.StartNew(() => 42);

        Assert.AreEqual(42, result);
    }

    [TestMethod]
    public void StartNew_WithAction_ThrowsNotImplementedException()
    {
        var service = new TaskService();

        Assert.Throws<NotImplementedException>(() => service.StartNew(() => { }));
    }

    [TestMethod]
    public void StartNew_WithActionAndCancellationToken_ThrowsNotImplementedException()
    {
        var service = new TaskService();

        Assert.Throws<NotImplementedException>(
            () => service.StartNew(() => { }, CancellationToken.None));
    }
}
