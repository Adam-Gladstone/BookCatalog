using CommandLine;
using CommandLine.Text;
using Spectre.Console;

namespace BookCatalog.TUI;

public class Options
{
    [Option('p', "path", Required = true, HelpText = "The path to the location of the books.")]
    public string Path { get; set; } = string.Empty;
}

public class BookItem
{
    public int Id { get; set; }

    public string? Category { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public override string ToString() => $"{Title}";
}


internal class Program
{
    static void Main(string[] args)
    {
        var parser = new CommandLine.Parser(with => with.HelpWriter = null);

        var parserResult = parser.ParseArguments<Options>(args);

        parserResult
            .WithParsed<Options>(options => Run(options))
            .WithNotParsed(errs => DisplayHelp(parserResult, errs));

        return;
    }

    private static void Run(Options options)
    {
        if (!string.IsNullOrWhiteSpace(options.Path))
        {
            if (!Path.Exists(options.Path))
            {
                AnsiConsole.MarkupLineInterpolated($"[bold red]✗ Error:[/] The path to the location of the books ({options.Path}) does not exist.");
                return;
            }
        }

        AnsiConsole.MarkupLineInterpolated($"[green]✓ Building the catalog from books in '{options.Path}'.[/]");

        List<BookItem> books = [];
        var count = 0;

        AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .Start("Building catalog...", ctx =>
            {
                count = BuildCatalog(options.Path, books);
            });

        AnsiConsole.MarkupLineInterpolated($"[green]✓ The catalog contains {count} books.[/]");

        ProcessUserInput(books);

    }

    static void DisplayHelp<T>(ParserResult<T> result, IEnumerable<Error> errs)
    {
        HelpText? helpText = null;

        if (errs.IsVersion())  //check if error is version request
        {
            helpText = HelpText.AutoBuild(result);
        }
        else
        {
            helpText = HelpText.AutoBuild(result, h =>
            {
                //configure help
                h.AdditionalNewLineAfterOption = false;
                h.Heading = "BookCatalog.TUI 1.0.0-beta";
                h.Copyright = "2026 Adam Gladstone";

                return HelpText.DefaultParsingErrorsHandler(result, h);
            }, e => e);
        }
        Console.WriteLine(helpText);
    }

    private static void ProcessUserInput(List<BookItem> books)
    {
        for (;;)
        {
            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("Select an [green]option[/]:")
                    .AddChoices("Search", "Quit"));

            if (choice == "Search")
            {
                var results = Search(books);
                var count = results.Count;

                if (count == 0)
                {
                    AnsiConsole.MarkupLineInterpolated($"[bold yellow]:white_question_mark:[/] No results found for the search term you entered.");
                }
                else
                {
                    AnsiConsole.MarkupLineInterpolated($"[bold green]:📚:[/] Found {count} items.");

                    var titles = BuildChoices(results);

                    var selected = AnsiConsole.Prompt(
                        new SelectionPrompt<string>()
                            .Title("Select one of the [green]titles[/]:")
                            .PageSize(10)
                            .AddChoices(titles));

                    AnsiConsole.MarkupLine($"[blue]Selected {selected}[/]");

                    var index = GetIndexFromSelection(selected);

                    var selectedBook = books[index];

                    _ = Execute(selectedBook.Path);
                }
            }
            else // Quit
            {
                return;
            }
        }
    }

    private static string[] BuildChoices(List<BookItem> results)
    {
        var count = results.Count;
        var titles = new string[count];

        for (var i = 0; i < count; i++)
        {
            var result = results[i];
            titles[i] = $"{result.Id}: {result.Title}";
        }

        return titles;
    }

    private static int GetIndexFromSelection(string selected)
    {
        var parts = selected.Split(':');
        var index = Convert.ToInt32(parts[0]);
        return index;
    }

    private static System.Diagnostics.Process Execute(string path)
    {
        System.Diagnostics.ProcessStartInfo info = new System.Diagnostics.ProcessStartInfo(path)
        {
            RedirectStandardError = false,
            RedirectStandardOutput = false,
            UseShellExecute = true
        };

        System.Diagnostics.Process p = new System.Diagnostics.Process
        {
            StartInfo = info
        };

        p.Start();

        return p;
    }

    private static int BuildCatalog(string path, List<BookItem> bookItems)
    {
        var files = Directory.GetFiles(path, "*.*", SearchOption.AllDirectories)
            .Where(s => s.EndsWith(".pdf") || s.EndsWith(".djvu"));

        var id = 0;
        foreach (var file in files)
        {
            var entry = new BookItem()
            {
                Id = id++,
                Category = GetCategoryFromDirectory(file),
                Title = Path.GetFileNameWithoutExtension(file),
                Path = file
            };

            bookItems.Add(entry);
        }

        return bookItems.Count;
    }

    private static List<BookItem> Search(List<BookItem> bookItems)
    {
        var term = AnsiConsole.Ask<string>("Enter a [green]search term[/]?");
        if (term.Length == 1)   // e.g. Search for 'R'
            term += " ";

        List<BookItem> results = [];

        if (!string.IsNullOrEmpty(term))
        {
            results = bookItems.FindAll(item => item.Title.Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            AnsiConsole.MarkupLineInterpolated($"[bold red]✗ Error:[/] The search term is empty.");
        }

        return results;
    }

    private static string GetCategoryFromDirectory(string file)
    {
        var category = "";
        var directories = file.Split(Path.DirectorySeparatorChar);
        if (directories.Length > 0)
        {
            category = directories[^2] ?? "";
        }
        return category;
    }
}
