namespace AsyncParallelDemo.Domain;

/// <summary>
/// L'auto percorre la console mentre il programma conta i numeri primi fino a un limite.
/// Il conteggio è vero lavoro CPU; l'animazione scandita rende visibile il lavoro che gli si sovrappone.
/// </summary>
public static class CarMachineExperiment
{
    private const int Frames = 36;
    private const int FrameDelayMilliseconds = 120;
    private const int PrimeSearchLimit = 6_000_000;
    private const string Car = "  o_o\\";

    // Versione sincrona: il thread disegna l'auto e si blocca in Thread.Sleep a ogni fotogramma.
    // Solo dopo l'animazione esegue il conteggio CPU; i due lavori quindi non si sovrappongono.
    public static void RunSynchronously()
    {
        PrepareScreen("VERSIONE SINCRONA", "Prima si muove l'auto, poi il thread conta i numeri primi.");
        var totalTimer = System.Diagnostics.Stopwatch.StartNew();

        for (int frame = 0; frame < Frames; frame++)
        {
            RenderCar(frame);
            Thread.Sleep(FrameDelayMilliseconds); // Il thread corrente resta occupato per tutta la pausa.
        }

        RenderStatus($"Calcolo CPU: primi fino a {PrimeSearchLimit:N0} (in corso, thread bloccato)...");
        int primeCount = CountPrimes(PrimeSearchLimit);
        totalTimer.Stop();
        Console.SetCursorPosition(0, 6);
        Console.WriteLine($"Primi trovati: {primeCount:N0} | tempo totale: {totalTimer.ElapsedMilliseconds} ms.");
        Console.SetCursorPosition(0, 7);
        Console.WriteLine("Fine versione sincrona.");
    }

    // Versione async: l'animazione attende i suoi intervalli, mentre Task.Run esegue il conteggio CPU sul ThreadPool.
    // async/await coordina l'attesa; Task.Run è la parte che sposta il calcolo su un worker thread.
    public static async Task RunAsynchronouslyAsync() // il task dovrà ritornare appena avrà terminato un risultato
    {
        PrepareScreen("VERSIONE ASINCRONA", "L'auto si muove mentre il ThreadPool conta i numeri primi.");
        var totalTimer = System.Diagnostics.Stopwatch.StartNew();

        Task carTask = AnimateCarAsync();
        RenderStatus($"Calcolo CPU: primi fino a {PrimeSearchLimit:N0} (in corso, esguito da un altro thread)...");

        // Task.run evita di eseguire una certa azione sul thread corrente (principale) che coordina la dimostrazione
        Task<int> primeTask = Task.Run(() => CountPrimes(PrimeSearchLimit)); 

        await Task.WhenAll(carTask, primeTask);
        int primeCount = await primeTask;

        totalTimer.Stop();

        Console.SetCursorPosition(0, 6);
        Console.WriteLine($"Primi trovati: {primeCount:N0} | tempo totale: {totalTimer.ElapsedMilliseconds} ms.");
        Console.SetCursorPosition(0, 7);
        Console.WriteLine("Fine versione asincrona: animazione e calcolo completati.");
    }


    // anichè thread thread.sleep, usiamo Task.Delay, che sospende solo questa operazione fino all'esecuzione
    //del prossumo rendering della macchina.
    // Questo lo facciamo perchè nessun thread deve rimanere in status di "sleep" (non deve dormire)
    // in quanto vogliamo che quel thread possa essere usato per altre continuazioni, attività, etc..
    private static async Task AnimateCarAsync()
    {
        for (int frame = 0; frame < Frames; frame++)
        {
            RenderCar(frame);
            await Task.Delay(FrameDelayMilliseconds); // Il thread corrente resta libero per altre attività.
        }
    }


    // Algoritmo didattico: per ogni candidato basta provare divisori fino alla radice quadrata.
    // Il costo rende visibile un lavoro CPU reale; il calcolo resta sincrono dentro al worker di Task.Run.
    private static int CountPrimes(int limit)
    {
        int count = 0;
        for (int candidate = 2; candidate <= limit; candidate++)
        {
            bool isPrime = true;
            for (int divisor = 2; divisor <= candidate/divisor; divisor++)
            {
                if (candidate % divisor == 0)
                {
                    isPrime = false;
                    break; // Un divisore basta a escludere il candidato.
                }
            }
            if (isPrime) 
				count++;
        }
        return count;
    }

    // Prepara righe fisse per aggiornare auto e stato senza scorrere tutta la schermata.
    private static void PrepareScreen(string title, string explanation)
    {
        Console.Clear();
        Console.WriteLine(title);
        Console.WriteLine(explanation);
        Console.WriteLine("Il conteggio CPU è identico nelle due prove; cambia quando viene eseguito.");
        Console.WriteLine();
        Console.WriteLine();
        Console.WriteLine();
        Console.WriteLine();
    }

    // Più attività possono scrivere sulla console; il lock rende indivisibile ogni aggiornamento di posizione.
    private static readonly object ConsoleLock = new();

    private static void RenderCar(int frame)
    {
        lock (ConsoleLock)
        {
            const int row = 4;
            int maxOffset = Math.Max(0, Math.Min(50, Console.WindowWidth - Car.Length - 1));
            int offset = (int)((long)frame * maxOffset / (Frames - 1));
            Console.SetCursorPosition(0, row);
            Console.Write(new string(' ', maxOffset + Car.Length + 2)); // Cancella la posizione precedente dell'auto.
            Console.SetCursorPosition(offset, row);
            Console.Write(Car);
        }
    }

    private static void RenderStatus(string message)
    {
        lock (ConsoleLock)
        {
            Console.SetCursorPosition(0, 5);
            Console.Write(message.PadRight(Math.Max(1, Console.WindowWidth - 1)));
        }
    }
}