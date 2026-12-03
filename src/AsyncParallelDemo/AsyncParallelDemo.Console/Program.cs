using AsyncParallelDemo.Domain;

public static class Program
{
    // Main è async perché alcune prove restituiscono Task:
    // await le attende mantenendo leggibile il flusso.
    private static async Task Main()
    {
        bool exit = false;

        while (!exit)
        {
            ShowMenu();
            Console.Write("Scegli un esperimento: ");
            string? choice = Console.ReadLine();
            Console.WriteLine();

            // Ogni voce del menu delega il lavoro alla classe Domain dell'esperimento corrispondente.
            switch (choice)
            {
                case "1":
                    CarMachineExperiment.RunSynchronously(); //bloccante
                    break;
                case "2":
                    await CarMachineExperiment.RunAsynchronouslyAsync();
                    break;
                case "3":
                    break;
                case "4":
                    break;
                case "5":
                    break;
                case "6":
                    break;
                case "0":
                    exit = true;
                    Console.WriteLine("Chiusura del laboratorio.");
                    continue;
                default:
                    Console.WriteLine("Scelta non valida. Inserisci un numero da 0 a 6.");
                    break;
            }

            // La pausa lascia tempo per leggere risultati e misure prima di cancellarli col menu successivo.
            Console.WriteLine("\nEsperimento terminato. Premi INVIO per tornare al menu...");
            Console.ReadLine();
        }
    }

    // Raggruppare le prove nel menu aiuta a distinguere I/O asincrono da calcolo CPU parallelo.
    private static void ShowMenu()
    {
        Console.Clear();
        Console.WriteLine("ESPERIMENTO PRINCIPALE: macchina ASCII");
        Console.WriteLine("  1. Sincrono: la macchina si muove e il thread resta bloccato");
        Console.WriteLine("  2. Async/await + Task.Run: auto e calcolo CPU si sovrappongono");
        Console.WriteLine();
        Console.WriteLine("ALTRI ESPERIMENTI");
        Console.WriteLine("  3. Somma di quadrati: sequenziale contro Parallel.For");
        Console.WriteLine("  4. Race condition: incremento non protetto contro Interlocked");
        Console.WriteLine("  5. Benchmark: conteggio dei numeri primi sequenziale/parallelo");
        Console.WriteLine("  6. Analisi di un file di log: lettura sincrona contro asincrona");
        Console.WriteLine();
        Console.WriteLine("  0. Esci");
        Console.WriteLine();
    }
}