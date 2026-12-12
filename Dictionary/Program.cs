using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DictionaryApp
{
    public class DictionaryWord
    {
        public string Word { get; set; }
        public List<string> Translations { get; set; } = new List<string>();
    }
    public class Dictionary
    {
        public string Name { get; set; }
        public string SourceLang { get; set; }
        public string TargetLang { get; set; }
        public List<DictionaryWord> Words { get; set; } = new List<DictionaryWord>();
    }

    [JsonSourceGenerationOptions(WriteIndented = true)]
    [JsonSerializable(typeof(Dictionary))]
    [JsonSerializable(typeof(List<Dictionary>))]
    internal partial class DictionaryContext : JsonSerializerContext
    {
    }
    public class DictionaryFile
    {
        string filename;
        public DictionaryFile(string filename)
        {
            this.filename = filename;
        }
        public void Save(List<Dictionary> dictionaries)
        {
            using FileStream stream = new FileStream(filename, FileMode.Create);
            JsonSerializer.Serialize(stream, dictionaries, DictionaryContext.Default.ListDictionary);
        }
        public List<Dictionary> Load()
        {
            if (!File.Exists(filename))
                return new List<Dictionary>();

            using FileStream stream = new FileStream(filename, FileMode.Open);
            var dicts = JsonSerializer.Deserialize(stream, DictionaryContext.Default.ListDictionary);
            return dicts;
        }
    }
    public class DictionaryManager
    {
        public List<Dictionary> Dictionaries { get; set; } = new List<Dictionary>();
        public Dictionary? CreateDictionary(string sourceLang, string targetLang)
        {
            sourceLang = sourceLang.Trim().ToLower();
            targetLang = targetLang.Trim().ToLower();
            if (sourceLang == "" || targetLang == "")
                return null;

            string name = $"{sourceLang}-{targetLang}";
            var existing = GetDictionary(name);
            if (existing != null)
                return existing;

            var dict = new Dictionary
            {
                Name = name,
                SourceLang = sourceLang,
                TargetLang = targetLang
            };
            Dictionaries.Add(dict);
            return dict;
        }
        public Dictionary? GetDictionary(string name)
        {
            return Dictionaries.FirstOrDefault(d => d.Name.Equals(name.Trim().ToLower()));
        }
        public DictionaryWord? FindWord(Dictionary dict, string wordText)
        {
            return dict.Words.FirstOrDefault(w => w.Word.Equals(wordText.Trim().ToLower()));
        }
        public bool AddWord(Dictionary dict, string wordText, string translation)
        {
            wordText = wordText.Trim().ToLower();
            translation = translation.Trim().ToLower();
            if (wordText == "" || translation == "")
                return false;

            var existingWord = FindWord(dict, wordText);
            if (existingWord == null)
            {
                dict.Words.Add(new DictionaryWord
                {
                    Word = wordText,
                    Translations = new List<string> { translation }
                });
                return true;
            }

            if (!existingWord.Translations.Any(t => t.Equals(translation.ToLower())))
            {
                existingWord.Translations.Add(translation);
                return true;
            }

            return false;
        }
        public bool ReplaceWord(Dictionary dict, string oldWord, string newWord)
        {
            oldWord = oldWord.Trim().ToLower();
            newWord = newWord.Trim().ToLower();
            if (oldWord == "" || newWord == "")
                return false;

            var word = FindWord(dict, oldWord);
            if (word == null)
                return false;

            var target = FindWord(dict, newWord);
            if (target != null && target != word)
            {
                foreach (var item in word.Translations)
                {
                    if (!target.Translations.Any(t => t.Equals(item.ToLower())))
                        target.Translations.Add(item);
                }
                dict.Words.Remove(word);
                return true;
            }

            word.Word = newWord;
            return true;
        }
        public bool ReplaceTranslation(Dictionary dict, string wordText, string oldTr, string newTr)
        {
            oldTr = oldTr.Trim().ToLower();
            newTr = newTr.Trim().ToLower();
            if (oldTr == "" || newTr == "")
                return false;

            var word = FindWord(dict, wordText);
            if (word == null)
                return false;

            int index = word.Translations.IndexOf(oldTr);
            if (index < 0)
                return false;

            word.Translations[index] = newTr;
            return true;
        }
        public bool RemoveWord(Dictionary dict, string wordText)
        {
            var word = FindWord(dict, wordText);
            if (word == null)
                return false;

            return dict.Words.Remove(word);
        }
        public bool RemoveTranslation(Dictionary dict, string wordText, string translation)
        {
            var word = FindWord(dict, wordText);
            if (word == null || word.Translations.Count <= 1)
                return false;

            var target = word.Translations.FirstOrDefault(t => t.Equals(translation.Trim().ToLower()));
            if (target == null)
                return false;

            word.Translations.Remove(target);
            return true;
        }
    }
    public class DictionaryFacade
    {
        DictionaryManager manager;
        DictionaryFile file;
        public DictionaryFacade(DictionaryManager manager, DictionaryFile file)
        {
            this.manager = manager;
            this.file = file;
        }
        public void LoadDictionaries()
        {
            manager.Dictionaries = file.Load();
        }
        public void SaveDictionaries()
        {
            file.Save(manager.Dictionaries);
        }
        public List<Dictionary> GetDictionaries()
        {
            return manager.Dictionaries;
        }
        public Dictionary? CreateDictionary(string sourceLang, string targetLang)
        {
            return manager.CreateDictionary(sourceLang, targetLang);
        }
        public DictionaryWord? FindWord(Dictionary dict, string wordText)
        {
            return manager.FindWord(dict, wordText);
        }
        public bool AddWordTranslation(Dictionary dict, string wordText, string translation)
        {
            return manager.AddWord(dict, wordText, translation);
        }
        public void Run()
        {
            LoadDictionaries();

            bool r = true;
            while (r)
            {
                Console.WriteLine();
                Console.WriteLine("Dictionary app");
                Console.WriteLine("1. Create dictionary");
                Console.WriteLine("2. Print all dictionaries");
                Console.WriteLine("3. Work with existed dictionary");
                Console.WriteLine("4. Search translation of word");
                Console.WriteLine("5. Export word and translations to file");
                Console.WriteLine("6. Save all dictionaries to file");
                Console.WriteLine("7. Exit");
                Console.Write(": ");

                if (!int.TryParse(Console.ReadLine(), out int choice))
                {
                    Console.WriteLine("Wrong choice");
                    continue;
                }

                switch (choice)
                {
                    case 1:
                        CreateDictionaryMenu();
                        break;
                    case 2:
                        PrintAllDictionaries();
                        break;
                    case 3:
                        WorkWithDictionary();
                        break;
                    case 4:
                        SearchWordMenu();
                        break;
                    case 5:
                        ExportWordMenu();
                        break;
                    case 6:
                        SaveDictionaries();
                        Console.WriteLine("Saved successfully.");
                        break;
                    case 7:
                        r = false;
                        break;
                    default:
                        Console.WriteLine("Wrong choice");
                        break;
                }
            }
        }
        private void CreateDictionaryMenu()
        {
            Console.Write("Enter source language: ");
            string source = Console.ReadLine();
            Console.Write("Enter target language: ");
            string target = Console.ReadLine();

            var dict = CreateDictionary(source, target);
            if (dict != null)
                Console.WriteLine($"Dictionary '{dict.Name}' created.");
            else
                Console.WriteLine("Error creating dictionary.");
        }
        private void PrintAllDictionaries()
        {
            var dicts = GetDictionaries();
            if (dicts.Count == 0)
            {
                Console.WriteLine("There are no dictionaries.");
                return;
            }

            Console.WriteLine("Existed dictionaries:");
            for (int i = 0; i < dicts.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {dicts[i].Name} - {dicts[i].Words.Count} words");
            }
        }
        private Dictionary? SelectDictionary()
        {
            var dicts = GetDictionaries();
            if (dicts.Count == 0)
            {
                Console.WriteLine("There are no dictionaries.");
                return null;
            }

            PrintAllDictionaries();
            Console.Write("Select dictionary (0 to cancel): ");
            if (!int.TryParse(Console.ReadLine(), out int dictNum))
            {
                Console.WriteLine("Wrong choice");
                return null;
            }

            if (dictNum == 0)
                return null;

            if (dictNum >= 1 && dictNum <= dicts.Count)
                return dicts[dictNum - 1];

            Console.WriteLine("Wrong choice");
            return null;
        }
        private void WorkWithDictionary()
        {
            var dict = SelectDictionary();
            if (dict == null)
                return;

            bool rSub = true;
            while (rSub)
            {
                Console.WriteLine();
                Console.WriteLine($"Dictionary: {dict.Name}");
                Console.WriteLine("1. Add word with translation");
                Console.WriteLine("2. Replace word");
                Console.WriteLine("3. Replace translation");
                Console.WriteLine("4. Remove word");
                Console.WriteLine("5. Remove translation");
                Console.WriteLine("6. Print all words");
                Console.WriteLine("7. Exit to previous menu");
                Console.Write(": ");

                if (!int.TryParse(Console.ReadLine(), out int choiceSub))
                {
                    Console.WriteLine("Wrong choice");
                    continue;
                }
                switch (choiceSub)
                {
                    case 1:
                        Console.Write("Enter word: ");
                        string word = Console.ReadLine();
                        Console.Write("Enter translation: ");
                        string translation = Console.ReadLine();
                        if (AddWordTranslation(dict, word, translation))
                            Console.WriteLine("Added successfully.");
                        else
                            Console.WriteLine("Error.");
                        break;

                    case 2:
                        Console.Write("Enter word: ");
                        string oldWord = Console.ReadLine();
                        Console.Write("Enter new word to replace: ");
                        string newWord = Console.ReadLine();
                        if (manager.ReplaceWord(dict, oldWord, newWord))
                            Console.WriteLine("Replaced successfully.");
                        else
                            Console.WriteLine("Error.");
                        break;

                    case 3:
                        Console.Write("Enter word: ");
                        string searchWord = Console.ReadLine();
                        var foundTranslations = FindWord(dict, searchWord);
                        if (foundTranslations == null)
                        {
                            Console.WriteLine("Word not found.");
                            break;
                        }
                        Console.WriteLine($"Translations: {string.Join(", ", foundTranslations.Translations)}");
                        Console.Write("Translation to replace: ");
                        string oldTr = Console.ReadLine();
                        Console.Write("Enter new translation: ");
                        string newTr = Console.ReadLine();
                        if (manager.ReplaceTranslation(dict, searchWord, oldTr, newTr))
                            Console.WriteLine("Replaced successfully.");
                        else
                            Console.WriteLine("Error.");
                        break;

                    case 4:
                        Console.Write("Enter word to remove: ");
                        string rWord = Console.ReadLine();
                        if (manager.RemoveWord(dict, rWord))
                            Console.WriteLine("Removed successfully.");
                        else
                            Console.WriteLine("Error.");
                        break;

                    case 5:
                        Console.Write("Enter word: ");
                        string remTrWord = Console.ReadLine();
                        var foundForRemove = FindWord(dict, remTrWord);
                        if (foundForRemove == null)
                        {
                            Console.WriteLine("Word not found.");
                            break;
                        }
                        if (foundForRemove.Translations.Count <= 1)
                        {
                            Console.WriteLine("Cannot remove the last translation of a word.");
                            break;
                        }
                        Console.WriteLine($"Translations: {string.Join(", ", foundForRemove.Translations)}");
                        Console.Write("Enter translation to remove: ");
                        string trToRemove = Console.ReadLine();
                        if (manager.RemoveTranslation(dict, remTrWord, trToRemove))
                            Console.WriteLine("Translation removed successfully.");
                        else
                            Console.WriteLine("Error.");
                        break;

                    case 6:
                        if (dict.Words.Count == 0)
                        {
                            Console.WriteLine("Dictionary is empty.");
                        }
                        else
                        {
                            foreach (var w in dict.Words)
                            {
                                Console.WriteLine($"{w.Word} - {string.Join(", ", w.Translations)}");
                            }
                        }
                        break;

                    case 7:
                        rSub = false;
                        break;

                    default:
                        Console.WriteLine("Wrong choice");
                        break;
                }
            }
        }
        private void SearchWordMenu()
        {
            var dict = SelectDictionary();
            if (dict == null)
                return;

            Console.Write("Enter word to search: ");
            string wordText = Console.ReadLine();
            var found = FindWord(dict, wordText);
            if (found == null)
            {
                Console.WriteLine("Word not found.");
                return;
            }

            Console.WriteLine($"{found.Word} ({dict.Name}): {string.Join(", ", found.Translations)}");
        }
        private void ExportWordMenu()
        {
            var dict = SelectDictionary();
            if (dict == null)
                return;

            Console.Write("Enter word to export: ");
            string wordText = Console.ReadLine();
            var found = FindWord(dict, wordText);
            if (found == null)
            {
                Console.WriteLine("Word not found.");
                return;
            }

            Console.Write("Enter output file name (ex. words.txt): ");
            string fileName = Console.ReadLine().Trim();
            if (fileName == "")
            {
                Console.WriteLine("Invalid file name.");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.Append($"Dictionary: {dict.Name}\n");
            sb.Append($"Word: {found.Word}\n");
            sb.Append("Translations:\n");
            foreach (var tr in found.Translations)
            {
                sb.Append($"\t{tr}\n");
            }

            using StreamWriter sw = new StreamWriter(fileName, false);
            sw.Write(sb.ToString());
            Console.WriteLine($"Exported to '{fileName}'.");
        }
    }
    internal class Program
    {
        static void Main(string[] args)
        {
            DictionaryManager manager = new DictionaryManager();
            DictionaryFile file = new DictionaryFile("dicts.json");
            DictionaryFacade facade = new DictionaryFacade(manager, file);

            facade.Run();
        }
    }
}