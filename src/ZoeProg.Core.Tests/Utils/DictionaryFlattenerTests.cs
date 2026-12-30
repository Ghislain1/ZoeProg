namespace ZoeProg.Core.Tests.Utils;

using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ZoeProg.Core.Utils;

[TestClass]
public class DictionaryFlattenerTests
{
    [TestMethod]
    public void Flatten_CombinesKeyAndValues()
    {
        var dictionary = new Dictionary<string, IEnumerable<string>>
        {
            ["Fruit"] = new[] { "Apple", "Banana" },
            ["Color"] = new[] { "Red" },
        };

        var result = DictionaryFlattener.Flatten(dictionary).ToList();

        CollectionAssert.AreEquivalent(
            new[] { "Fruit: Apple", "Fruit: Banana", "Color: Red" },
            result);
    }

    [TestMethod]
    public void Flatten_WithEmptyDictionary_ReturnsEmptyCollection()
    {
        var dictionary = new Dictionary<string, IEnumerable<string>>();

        var result = DictionaryFlattener.Flatten(dictionary);

        Assert.AreEqual(0, result.Count);
    }
}
