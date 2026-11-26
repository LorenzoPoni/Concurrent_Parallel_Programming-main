using System.Data.Common;
using System.Dynamic;

public class ProducerConsumerExperiment
{
    private const int BufferSize = 4; //grandezza della tavole in cui metter i piatti con il cibo
    private const int NProducers = 2; 
    private const int NConsumers = 2;

    private const int NumeroRichieste = 20; // numero massimo di richieste

    private const int stopExecution = -1; // far terminare l'esecuzione del software, in quanto altrimenti tutti i consumers
    // e tutti i producers continuerebbero all'infinito a fare il loro lavoro.

    public void Run()
    {   
        // Mi serve una struttura dati per posizionare i prodotti creati e consumati
        Queue<int> buffer = new();

        var spaziDisponibili = new SemaphoreSlim(BufferSize, BufferSize); //semaforo per i produttori
        var elementiDisponibili = new SemaphoreSlim(0, BufferSize);
        var accessoTavola = new SemaphoreSlim(1, 1); // Accesso alla tavola in maniera mutualmente esclusiva
        Thread[] produttori = new Thread[NProducers];
        Thread[] consumatori = new Thread[NConsumers];
        
        int nextId = 0; 
        int articoliConsumati = 0; // numero articoli consumati totali durante l'esecuzione fino allo stopExecution
        int articoliProdotti = 0; // numero articoli prodotti totali durante l'esecuzione fino allo stopExecution

        //TODO: implementazione dei metodi per produrre e consumare

        //Start dei consumatori e produttori
        for (int i = 0; i < NConsumers; i++)
        {
            int id = i +1;
            // i corrisponde all'ID del thread corrent
            consumatori[i] = new Thread(() => ConsumeSomeProduct(
                id,
                buffer,
                spaziDisponibili,
                elementiDisponibili,
                accessoTavola,
                ref articoliConsumati
            ));
            consumatori[i].Start();

        }

        for (int i = 0; i < NProducers; i++)
        {
            int id = i +1;
            // i corrisponde all'ID del thread corrent
            produttori[i] = new Thread(() => ProduceSomeProduct(
                id,
                buffer,
                spaziDisponibili,
                elementiDisponibili,
                accessoTavola,
                ref nextId, // passaggio per riferimento (in memoria), anzichè per copia
                ref articoliProdotti
            ));
            produttori[i].Start();

        }

        // Attendo terminazione dei consumatori e produttori
        foreach(Thread consumatore in consumatori)
        {
            consumatore.Join();
        }

        // gestibili più faiclmente solo con le Join(), ma in questo modo ho una garaniza maggiore    
        // Ogni consumatore deve ricevere il proprio stop, altrimenti andrebbe in attesa all'infinito
        for(int i = 0; i < NConsumers; i++)
        {
            // richiedo lo spazio
            spaziDisponibili.Wait();

            accessoTavola.Wait();

            try
            {
                buffer.Enqueue(stopExecution);
                Console.WriteLine("MAIN THREAD: ho inserito una gurdia/sentinella.");
            }
            finally
            {
                accessoTavola.Release();
            }
            
            // risveglio un consumatore che attende un elemento da consumare
            elementiDisponibili.Release();
        }

        foreach(Thread produttore in produttori)
        {
            produttore.Join();
        }

        Console.WriteLine("FINAL RESULT_ \n");
        Console.WriteLine($"Richieste prodotte: {articoliProdotti}");
        Console.WriteLine($"Richieste completate: {articoliConsumati}");
    }

    private void ConsumeSomeProduct(
        int id, 
        Queue<int> buffer, 
        SemaphoreSlim spaziDisponibili, 
        SemaphoreSlim elementiDisponibili, 
        SemaphoreSlim accessoTavola, 
        ref int articoliProdotti
    )
    {
        // voglio sempre consumare
        while(true)
        {
            // evita di accedere alla coda quando è vuota
            elementiDisponibili.Wait();
            int item;

            // rendo mutualmente esclusivo l'accesso alla tavola
            accessoTavola.Wait();
            
            // tentare di prelevare dalla coda (tavola) un elemento (numero, in un caso reale può essere una brioche)
            try
            {
                item = buffer.Dequeue();
                Console.WriteLine($"Consumato elemento: {item} da consumerId: {id}");
            }
            finally
            {
                // rilascio l'accesso alla tavola dopo aver consumato
                accessoTavola.Release();
            }
            // rilascio semaforo dopo aver eventualmente consumato.
            spaziDisponibili.Release();

            if (item == stopExecution)
            {
                Console.WriteLine($"ConsumerId: {id}, termino");
                return;
            }

            Thread.Sleep(Random.Shared.Next(100, 250)); // i consumer aspetteranno 
            Interlocked.Increment(ref articoliProdotti);
            Console.WriteLine($"consumerId: {id}, termina");
        }
    }

    private void ProduceSomeProduct(
        int id, 
        Queue<int> buffer, 
        SemaphoreSlim spaziDisponibili, 
        SemaphoreSlim elementiDisponibili, 
        SemaphoreSlim accessoTavola, 
        ref int nextId,
        ref int articoliProdotti
    )
    {
        // Per sempre, finchè thread non viene killato o fermato per altri motivi di syncronization
        while (true)
        {
            // per evitare il fatto cge più thread possano creare Item Identici, devo garantire l'unicità
            int foodItem = Interlocked.Increment(ref nextId); // è come fare la lock nel laboratorio "ThreadDemo"

            if(foodItem > NumeroRichieste)
            {
                break;
            }

            //Attendo uno spazio libero nel buffer
            spaziDisponibili.Wait();

            try
            {
                try
                {
                    // Se ho questo permesso, ovvero posso accedere alla tavola, allora riempo un posto della tavola
                    accessoTavola.Wait();
                    buffer.Enqueue(foodItem); // aggiungo un elemento alla mia coda di produzione (tavola)
                    Interlocked.Increment(ref nextId);
                    Console.WriteLine($"ProducerId: {id}, Item: {foodItem}, Buffer count: {buffer.Count}");
                }
                finally
                {
                    accessoTavola.Release(); 
                }         
            }
            catch
            {   // restituisco lo spazio se qualcosa non è andato a buon fine.
                spaziDisponibili.Release();
            }

            // Segnalare che è possibile d'ora in poi poter accedere a nuovi foodItems ai consumatori.
            elementiDisponibili.Release();
            Thread.Sleep(Random.Shared.Next(100, 250)); // i producer aspetteranno tempi diversi.
        }
    }

}