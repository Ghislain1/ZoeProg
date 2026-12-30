namespace ZoeProg.PlugIns.CleanUp.Tests.Services;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Prism.Events;
using ZoeProg.PlugIns.CleanUp.Services;

[TestClass]
public class CleanupServiceTests
{
    private string tempDirectory = null!;

    [TestInitialize]
    public void Initialize()
    {
        this.tempDirectory = Path.Combine(
            Path.GetTempPath(),
            "ZoeProgTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(this.tempDirectory);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(this.tempDirectory))
        {
            Directory.Delete(this.tempDirectory, true);
        }
    }

    [TestMethod]
    public void Constructor_WithNullEventAggregator_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new CleanupService(null!));
    }

    [TestMethod]
    public void GetPresetDirectories_ReturnsPresetLocations()
    {
        var service = new CleanupService(new EventAggregator());

        var directories = service.GetPresetDirectories();

        Assert.IsNotNull(directories);
        CollectionAssert.Contains(directories.Keys.ToList(), "Temporary Directory");
        CollectionAssert.Contains(directories.Keys.ToList(), "Win Temporary Directory");
        CollectionAssert.Contains(directories.Keys.ToList(), "Windows Installer Cache");
        CollectionAssert.Contains(directories.Keys.ToList(), "Windows Update Cache");
        CollectionAssert.Contains(directories.Keys.ToList(), "Windows Logs Directory");
        CollectionAssert.Contains(directories.Keys.ToList(), "Prefetch Cache");
        CollectionAssert.Contains(directories.Keys.ToList(), "Crash Dump Directory");
        Assert.AreEqual(Path.GetTempPath(), directories["Temporary Directory"]);
    }

    [TestMethod]
    public async Task GetAllAsync_WithLocationFolder_ReturnsAllFilesRecursively()
    {
        var nestedDirectory = Path.Combine(this.tempDirectory, "nested");
        Directory.CreateDirectory(nestedDirectory);
        var firstFile = Path.Combine(this.tempDirectory, "first.txt");
        var secondFile = Path.Combine(nestedDirectory, "second.log");
        await File.WriteAllTextAsync(firstFile, "first");
        await File.WriteAllTextAsync(secondFile, "second");
        var service = new CleanupService(new EventAggregator());

        var result = (await service.GetAllAsync(this.tempDirectory, CancellationToken.None)).ToList();

        Assert.AreEqual(2, result.Count);
        CollectionAssert.AreEquivalent(
            new[] { firstFile, secondFile },
            result.Select(item => item.Path).ToList());

        var firstItem = result.Single(item => item.Path == firstFile);
        Assert.AreEqual("first.txt", firstItem.Name);
        Assert.AreEqual(".txt", firstItem.Extension);
        Assert.IsTrue(firstItem.Size.EndsWith(" KB", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task GetAllAsync_WithCancelledToken_ThrowsTaskCanceledException()
    {
        var service = new CleanupService(new EventAggregator());

        await Assert.ThrowsAsync<TaskCanceledException>(
            () => service.GetAllAsync(this.tempDirectory, new CancellationToken(true)));
    }

    [TestMethod]
    public async Task DeleteAsync_WithExistingFile_DeletesFile()
    {
        var filePath = Path.Combine(this.tempDirectory, "delete-me.txt");
        await File.WriteAllTextAsync(filePath, "content");
        var service = new CleanupService(new EventAggregator());
        var errors = new List<Exception>();

        await service.DeleteAsync(filePath, errors.Add);

        Assert.IsFalse(File.Exists(filePath));
        Assert.AreEqual(0, errors.Count);
    }

    [TestMethod]
    public async Task DeleteAsync_WhenDeletionFails_InvokesErrorCallback()
    {
        var service = new CleanupService(new EventAggregator());
        Exception? capturedException = null;

        await service.DeleteAsync(null!, exception => capturedException = exception);

        Assert.IsNotNull(capturedException);
        Assert.IsInstanceOfType<ArgumentNullException>(capturedException);
    }

    [TestMethod]
    public void GetAll_ThrowsNotImplementedException()
    {
        var service = new CleanupService(new EventAggregator());

        Assert.Throws<NotImplementedException>(() => service.GetAll());
    }

    [TestMethod]
    public async Task GetAllAsync_WithoutLocationFolder_ThrowsNotImplementedException()
    {
        var service = new CleanupService(new EventAggregator());

        await Assert.ThrowsAsync<NotImplementedException>(
            () => service.GetAllAsync(CancellationToken.None));
    }

    [TestMethod]
    public async Task DelayBasedOperations_CompleteSuccessfully()
    {
        var service = new CleanupService(new EventAggregator());
        var completed = false;

        await service.CleanTempFilesAsync();
        await service.CleanTempFilesAsync(() => completed = true);
        await service.DeleteFileForDemoAsync();
        await service.LoadTempFilesAsync();

        Assert.IsFalse(completed);
    }
}
