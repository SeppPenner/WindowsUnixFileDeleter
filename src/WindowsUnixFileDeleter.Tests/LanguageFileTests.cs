// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LanguageFileTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the language files against the keys the code asks for.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace WindowsUnixFileDeleter.Tests;

/// <summary>
/// A class to test the language files against the keys the code asks for. <c>GetWord</c> returns <c>null</c> for an
/// unknown key and does not fall back to another language, so a missing key shows up as an empty message box at
/// runtime and nowhere else. These tests are the only place that notices it.
/// </summary>
[TestClass]
public class LanguageFileTests
{
    /// <summary>
    /// The directory the language files are deployed to, next to the assembly.
    /// </summary>
    private static readonly string LanguagesDirectory = Path.Combine(AppContext.BaseDirectory, "languages");

    /// <summary>
    /// Checks whether the language files are deployed next to the assembly at all. Without them the application
    /// dies while the language manager is loading them.
    /// </summary>
    [TestMethod]
    public void TheLanguageFilesAreDeployedNextToTheAssembly()
    {
        Assert.IsTrue(Directory.Exists(LanguagesDirectory), $"The directory {LanguagesDirectory} is missing.");
        Assert.IsTrue(GetLanguageFiles().Count >= 2, "There have to be at least the German and the English file.");
    }

    /// <summary>
    /// Checks whether every key the code reads exists in every language file.
    /// </summary>
    [TestMethod]
    public void EveryLanguageFileContainsEveryKeyUsedByTheCode()
    {
        var keys = GetKeysUsedByTheCode();
        Assert.IsTrue(keys.Count > 0, "The keys are read by reflection, an empty list means the test is broken.");

        foreach (var file in GetLanguageFiles())
        {
            var words = GetWords(file);

            foreach (var key in keys)
            {
                Assert.IsTrue(words.ContainsKey(key), $"The key {key} is missing in {Path.GetFileName(file)}.");
            }
        }
    }

    /// <summary>
    /// Checks whether all language files contain the same keys, so that a word added to one file can't be forgotten
    /// in the other one.
    /// </summary>
    [TestMethod]
    public void AllLanguageFilesContainTheSameKeys()
    {
        var files = GetLanguageFiles();
        var expectedKeys = GetWords(files[0]).Keys.ToList();

        foreach (var file in files.Skip(1))
        {
            var keys = GetWords(file).Keys.ToList();
            CollectionAssert.AreEquivalent(expectedKeys, keys, $"{Path.GetFileName(file)} has other keys than {Path.GetFileName(files[0])}.");
        }
    }

    /// <summary>
    /// Checks whether every word has a translation, because an empty value ends up as an empty caption or an empty
    /// button just like a missing key does.
    /// </summary>
    [TestMethod]
    public void NoWordHasAnEmptyValue()
    {
        foreach (var file in GetLanguageFiles())
        {
            foreach (var word in GetWords(file))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(word.Value), $"The key {word.Key} has no value in {Path.GetFileName(file)}.");
            }
        }
    }

    /// <summary>
    /// Checks whether the language manager of the library really returns a word for every key. This is the code path
    /// the form takes, so it covers the loading of the files on top of their content.
    /// </summary>
    [TestMethod]
    public void TheLanguageManagerReturnsAWordForEveryKey()
    {
        var languageManager = new LanguageManager();
        var languages = languageManager.GetLanguages();

        Assert.IsTrue(languages.Count >= 2, "The language manager has to find at least the German and the English file.");

        foreach (var language in languages)
        {
            foreach (var key in GetKeysUsedByTheCode())
            {
                Assert.IsNotNull(language.GetWord(key), $"The language {language.Identifier} has no word for the key {key}.");
            }
        }
    }

    /// <summary>
    /// Gets the deployed language files.
    /// </summary>
    /// <returns>A <see cref="List{T}"/> of the full paths of the language files.</returns>
    private static List<string> GetLanguageFiles()
    {
        return Directory.EnumerateFiles(LanguagesDirectory, "*.xml").Order().ToList();
    }

    /// <summary>
    /// Gets the words of the given language file.
    /// </summary>
    /// <param name="file">The full path of the language file.</param>
    /// <returns>A <see cref="Dictionary{TKey,TValue}"/> of the keys and values of the file.</returns>
    private static Dictionary<string, string?> GetWords(string file)
    {
        return XDocument.Load(file)
            .Descendants("Word")
            .ToDictionary(word => (string?)word.Element("Key") ?? string.Empty, word => (string?)word.Element("Value"));
    }

    /// <summary>
    /// Gets the keys the code reads, taken from the constants of the <see cref="LanguageKeys"/> class by reflection.
    /// </summary>
    /// <returns>A <see cref="List{T}"/> of the keys used by the code.</returns>
    private static List<string> GetKeysUsedByTheCode()
    {
        return typeof(LanguageKeys)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string?)field.GetRawConstantValue() ?? string.Empty)
            .ToList();
    }
}
