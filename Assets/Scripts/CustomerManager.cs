using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// El pedido de un cliente
public class OrderData
{
    public int size;                            // 0 = grande, 1 = chico
    public List<int> pieces = new List<int>();  // pieza de cada capa, de abajo hacia arriba
    public int topping = -1;                    // -1 = sin topping
}

public class CustomerManager : MonoBehaviour
{
    public static CustomerManager Instance { get; private set; }

    [SerializeField] CakeBuilder cake;

    [Header("Clientes")]
    [SerializeField] GameObject[] customerPrefabs;
    [SerializeField] Transform spawnPoint;
    [SerializeField] Transform counterPoint;
    [SerializeField] Transform exitPoint;
    [SerializeField] float delayBetweenCustomers = 2f;
    [SerializeField] float resultTime = 2.5f;

    [Header("Pedidos")]
    [SerializeField] int minLayers = 1;
    [SerializeField] int maxLayers = 3;
    [SerializeField, Range(0f, 1f)] float toppingChance = 0.7f;
    [SerializeField] bool upOnlyOnTop = true;   // las piezas Up solo en la última capa

    [Header("Tiempo")]
    [SerializeField] float baseTime = 30f;
    [SerializeField] float timePerLayer = 20f;

    [Header("Audio")]
    [SerializeField, Range(0f, 1f)] float tensionFraction = 0.25f;  // con este tiempo restante cambia a música de tensión
    [SerializeField] int tickSeconds = 5;                            // tic en los últimos segundos

    [Header("Cliente VIP")]
    [SerializeField, Range(0f, 1f)] float vipChance = 0.2f;
    [SerializeField] float vipTimeMultiplier = 0.75f;   // tiene prisa
    [SerializeField] int vipPointsMultiplier = 2;

    [Header("Bonos")]
    [SerializeField] int maxStreakMultiplier = 3;       // racha de 3★: x2, x3...
    [SerializeField] int tipFast = 10;                  // propina si entregas con más de la mitad del tiempo
    [SerializeField] int tipVeryFast = 20;              // ...y con más de 3/4 del tiempo

    [Header("Modo infinito")]
    [SerializeField, Range(0f, 0.2f)] float endlessTimeDrop = 0.04f;   // cada pedido tiene 4 % menos de tiempo
    [SerializeField, Range(0.2f, 1f)] float endlessMinTime = 0.5f;    // ...hasta la mitad como mínimo

    [Header("Fila")]
    [SerializeField] float queueDistance = 1.6f;        // el siguiente cliente espera detrás, un poco de lado
    [SerializeField] float queueSide = 0.9f;

    public OrderData CurrentOrder { get; private set; }
    public bool OrderActive { get; private set; }      // cliente esperando en el mostrador
    public bool ShowingResult { get; private set; }
    public float TimeLeft { get; private set; }
    public float TimeTotal { get; private set; }
    public int LastStars { get; private set; }         // 0 = se acabó el tiempo
    public int LastScore { get; private set; }         // puntos totales del último pedido (con bonos)
    public int LastBaseScore { get; private set; }     // puntos sin bonos
    public int LastTip { get; private set; }
    public int LastStreakMultiplier { get; private set; } = 1;
    public bool CurrentIsVip { get; private set; }
    public int Streak { get; private set; }            // entregas de 3★ seguidas
    public bool TimerFrozen { get; set; }              // el tutorial congela el reloj
    public GameObject CurrentCustomer { get; private set; }   // el cliente en el mostrador (recibe la caja)
    public int Lives { get; private set; } = GameSettings.StartingLives;   // solo en modo infinito
    public bool LastLifeLost { get; private set; }     // el último pedido costó una vida

    [Header("Partida")]
    [SerializeField] int ordersPerGame = 5;
    [SerializeField, Range(1, 3)] int minStarsToPass = 2;  // estrellas mínimas para que cuente para ganar

    public CakeBuilder Cake => cake;
    public int OrdersTotal => ordersPerGame;
    public int MinStarsToPass => minStarsToPass;
    public int OrdersStarted { get; private set; }
    public int Delivered { get; private set; }         // todas las entregas
    public int Passed { get; private set; }            // entregas con minStarsToPass o más
    public int TotalScore { get; private set; }
    public int TotalStars { get; private set; }
    public bool GameOver { get; private set; }
    public bool Victory { get; private set; }
    public bool NewRecord { get; private set; }        // la puntuación superó el récord del modo
    public int PreviousBest { get; private set; }      // récord antes de esta partida
    public bool HardUnlockedNow { get; private set; }  // esta partida desbloqueó el modo Difícil
    public int NewToppingsUnlocked { get; private set; }

    int starsAtStart;   // estrellas totales al empezar: fija los toppings desbloqueados durante la partida

    void Awake() { Instance = this; }

    void OnDestroy()
    {
        SaveEndlessRecordIfQuitting();   // al salir al menú, reintentar o cerrar el juego (cambia la escena)
        if (Instance == this) Instance = null;
    }

    // En el infinito casi nunca se llega al final "normal": si el jugador sale a medias,
    // sus puntos también cuentan para el récord
    void SaveEndlessRecordIfQuitting()
    {
        if (GameSettings.HasLives && !GameOver && TotalScore > 0)
            GameSettings.SubmitScore(GameSettings.Mode, TotalScore);
    }

    void Start()
    {
        starsAtStart = Progress.TotalStars;
        if (customerPrefabs.Length == 0)
        {
            Debug.LogWarning("CustomerManager: no hay prefabs de clientes.");
            return;
        }
        StartCoroutine(CustomerLoop());
    }

    // Toppings que se pueden usar en esta partida para un tamaño (los primeros de la lista)
    public int ToppingsUnlockedFor(int size)
    {
        return Progress.UnlockedToppings(cake.GetSet(size).toppings.Length, starsAtStart);
    }

    // --- Rutas por la puerta ---

    Vector3[] PathIn(Vector3 destination)
    {
        DoorController door = DoorController.Instance;
        return door != null
            ? new[] { door.OutsidePoint(0.8f), door.InsidePoint(1.2f), destination }
            : new[] { destination };
    }

    // Al irse, sale por el lado contrario a la fila: así no se cruza de frente con el que llega
    Vector3[] PathOut()
    {
        DoorController door = DoorController.Instance;
        Vector3 lane = QueuePoint(-1f);
        return door != null
            ? new[] { lane, door.InsidePoint(1.2f), door.OutsidePoint(0.8f), door.OutsidePoint(3f) }
            : new[] { lane, exitPoint.position };
    }

    // Lugar de la fila: detrás del mostrador (hacia la puerta) y un poco de lado.
    // side = -1 da el lado contrario (el carril por donde salen los clientes)
    Vector3 QueuePoint(float sideSign = 1f)
    {
        Vector3 counter = counterPoint.position;
        DoorController door = DoorController.Instance;
        Vector3 toDoor = (door != null ? door.InsidePoint(1.2f) : spawnPoint.position) - counter;
        toDoor.y = 0f;
        toDoor = toDoor.sqrMagnitude > 0.01f ? toDoor.normalized : Vector3.forward;
        Vector3 side = Vector3.Cross(Vector3.up, toDoor);
        return counter + toDoor * queueDistance + side * queueSide * sideSign;
    }

    GameObject Spawn(out CustomerWalker walker)
    {
        GameObject prefab = customerPrefabs[Random.Range(0, customerPrefabs.Length)];
        // Si hay puerta, el cliente aparece afuera y entra por ella; si no, usa el punto de aparición
        DoorController door = DoorController.Instance;
        Vector3 start = door != null ? door.OutsidePoint(3f) : spawnPoint.position;
        Quaternion facing = door != null ? Quaternion.LookRotation(door.InsidePoint(0f) - start) : spawnPoint.rotation;
        GameObject customer = Instantiate(prefab, start, facing);
        walker = customer.GetComponent<CustomerWalker>();
        if (walker == null) walker = customer.AddComponent<CustomerWalker>();
        return customer;
    }

    IEnumerator CustomerLoop()
    {
        yield return new WaitForSeconds(delayBetweenCustomers);

        // 1. Llega el primer cliente
        GameObject customer = Spawn(out CustomerWalker walker);
        bool arrived = false;
        walker.WalkPath(PathIn(counterPoint.position), () => arrived = true);

        while (true)
        {
            while (!arrived) yield return null;
            customer.transform.rotation = counterPoint.rotation;
            CurrentCustomer = customer;

            // 2. Hace su pedido (más difícil conforme avanza la partida; a veces es VIP)
            int orderIndex = OrdersStarted;
            CurrentOrder = GenerateOrder(orderIndex);
            CurrentIsVip = orderIndex >= 1 && Random.value < vipChance;
            OrdersStarted++;
            LastStars = -1;
            if (CurrentIsVip) CustomerReaction.ShowVip(customer);

            if (GameSettings.HasTimer)
            {
                TimeTotal = (baseTime + timePerLayer * CurrentOrder.pieces.Count) * GameSettings.TimeMultiplier
                            * (CurrentIsVip ? vipTimeMultiplier : 1f) * EndlessTimeFactor(orderIndex);
                TimeLeft = TimeTotal;
            }
            else
            {
                TimeTotal = 0f;   // modo libre: sin tiempo
                TimeLeft = 0f;
            }
            OrderActive = true;
            AudioManager.Play(Sfx.OrderDing);

            bool tension = false;      // ya cambió a la música de tensión
            int lastTick = -1;         // último segundo en que sonó el tic

            // El siguiente cliente llega mientras atiendes a este y espera en la fila
            bool moreOrders = !GameSettings.EndsAfterOrders || OrdersStarted < ordersPerGame;
            GameObject next = null;
            CustomerWalker nextWalker = null;
            bool nextInLine = false;
            float spawnNextAt = Time.time + delayBetweenCustomers + 4f;

            while (OrderActive && (!GameSettings.HasTimer || TimeLeft > 0f))
            {
                if (GameSettings.HasTimer && !TimerFrozen)
                {
                    TimeLeft -= Time.deltaTime;

                    // Queda poco tiempo (25 %): música de tensión, una sola vez por pedido
                    if (!tension && TimeLeft < TimeTotal * tensionFraction)
                    {
                        tension = true;
                        AudioManager.PlayMusic(Music.Tension, 0.75f);
                    }

                    // Tic en cada segundo de los últimos 5 (más agudo en los últimos 3)
                    int second = Mathf.CeilToInt(TimeLeft);
                    if (second != lastTick && second > 0 && second <= tickSeconds)
                    {
                        lastTick = second;
                        AudioManager.Play(second <= 3 ? Sfx.TickHigh : Sfx.Tick);
                    }
                }

                if (moreOrders && next == null && Time.time >= spawnNextAt && !TimerFrozen)
                {
                    next = Spawn(out nextWalker);
                    GameObject n = next;
                    nextWalker.WalkPath(PathIn(QueuePoint()), () =>
                    {
                        nextInLine = true;
                        n.transform.rotation = Quaternion.LookRotation(Flat(counterPoint.position - n.transform.position));
                    });
                }
                yield return null;
            }

            if (tension) AudioManager.PlayMusic(Music.Game, 1f);

            // 3. Se acabó el tiempo sin entrega
            if (OrderActive)
            {
                OrderActive = false;
                LastStars = 0;
                LastScore = LastBaseScore = LastTip = 0;
                LastStreakMultiplier = 1;
                Streak = 0;
                AudioManager.Play(Sfx.OrderFail);
                StationController.Instance.ResetAll();
            }

            // Modo infinito: se pierde una vida si se acabó el tiempo o el pastel no aprobó
            LastLifeLost = GameSettings.HasLives && LastStars < minStarsToPass;
            if (LastLifeLost) Lives--;

            // 4. Reacciona, muestra el resultado y se va (enojado se va más rápido)
            CustomerReaction.Show(customer, LastStars);
            if (LastStars <= 0) walker.SpeedMultiplier = 1.6f;
            ShowingResult = true;
            yield return new WaitForSeconds(resultTime);
            ShowingResult = false;
            CurrentOrder = null;
            CurrentIsVip = false;
            CurrentCustomer = null;

            // Se va sin esperar: así el siguiente puede pasar al mostrador al mismo tiempo
            bool left = false;
            GameObject leaving = customer;
            walker.WalkPath(PathOut(), () => { left = true; Destroy(leaving); });

            // 5. ¿Terminó la partida?
            bool endless = GameSettings.HasLives;
            if ((GameSettings.EndsAfterOrders && OrdersStarted >= ordersPerGame) || (endless && Lives <= 0))
            {
                // El cliente que esperaba en la fila también se va
                if (next != null)
                {
                    GameObject n = next;
                    nextWalker.WalkPath(PathOut(), () => Destroy(n));
                }
                while (!left) yield return null;
                Victory = !endless && Passed >= GameSettings.RequiredCakes;   // el infinito no se gana: se aguanta
                PreviousBest = GameSettings.BestScore(GameSettings.Mode);
                NewRecord = TotalScore > 0 && GameSettings.SubmitScore(GameSettings.Mode, TotalScore);
                HardUnlockedNow = Progress.RecordGame(GameSettings.Mode, Victory);
                int maxToppings = 0;
                for (int s = 0; s < cake.SizeCount; s++) maxToppings = Mathf.Max(maxToppings, cake.GetSet(s).toppings.Length);
                NewToppingsUnlocked = Progress.UnlockedToppings(maxToppings) - Progress.UnlockedToppings(maxToppings, starsAtStart);
                GameOver = true;
                AudioManager.PlayMusic(Victory || (endless && NewRecord) ? Music.Victory : Music.Defeat, 0.3f);
                yield break;
            }

            // 6. Pasa el siguiente: el de la fila, o uno nuevo si todavía no había llegado
            arrived = false;
            if (next == null)
            {
                yield return new WaitForSeconds(delayBetweenCustomers);
                customer = Spawn(out walker);
                walker.WalkPath(PathIn(counterPoint.position), () => arrived = true);
            }
            else
            {
                while (!nextInLine) yield return null;   // termina de entrar antes de avanzar
                yield return new WaitForSeconds(0.6f);   // deja que el que se va arranque primero
                customer = next;
                walker = nextWalker;
                walker.WalkTo(counterPoint.position, () => arrived = true);
            }
        }
    }

    // Modo infinito: cada pedido tiene un poco menos de tiempo que el anterior
    float EndlessTimeFactor(int orderIndex)
    {
        if (!GameSettings.HasLives) return 1f;
        return Mathf.Max(endlessMinTime, 1f - endlessTimeDrop * orderIndex);
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.0001f ? v : Vector3.forward;
    }

    public bool TryDeliver()
    {
        if (!OrderActive) return false;

        LastStars = Evaluate(CurrentOrder);   // también calcula LastBaseScore
        Delivered++;
        if (LastStars >= minStarsToPass) Passed++;

        // Bonos: VIP (x2), racha de 3★ seguidas (x2, x3) y propina por rapidez
        Streak = LastStars >= 3 ? Streak + 1 : 0;
        LastStreakMultiplier = Streak >= 2 ? Mathf.Min(Streak, maxStreakMultiplier) : 1;
        float fraction = GameSettings.HasTimer && TimeTotal > 0f ? TimeLeft / TimeTotal : 0f;
        LastTip = LastStars >= 2 ? (fraction > 0.75f ? tipVeryFast : fraction > 0.5f ? tipFast : 0) : 0;
        LastScore = LastBaseScore * (CurrentIsVip ? vipPointsMultiplier : 1) * LastStreakMultiplier + LastTip;

        TotalScore += LastScore;
        TotalStars += LastStars;
        OrderActive = false;
        Progress.RecordDelivery(LastStars, Streak);

        AudioManager.Play(LastStars >= 3 ? Sfx.Stars3 : LastStars == 2 ? Sfx.Stars2 : Sfx.Stars1);
        return true;
    }

    // --- Pedidos ---

    OrderData GenerateOrder(int orderIndex)
    {
        OrderData order = new OrderData();
        order.size = Random.Range(0, cake.SizeCount);
        CakeLayerSet set = cake.GetSet(order.size);

        // Dificultad progresiva: las capas suben de minLayers a maxLayers a lo largo de la partida,
        // sin azar y sin bajar nunca (en modo libre, a lo largo de los primeros 7 pedidos).
        // Con 5 pedidos y de 1 a 3 capas: 1, 1, 2, 3, 3
        int top = Mathf.Min(maxLayers, cake.MaxLayers);
        int ramp = GameSettings.EndsAfterOrders ? Mathf.Max(1, ordersPerGame - 1) : 6;
        float progress = Mathf.Clamp01((float)orderIndex / ramp);
        int steps = top - minLayers + 1;   // cuántos niveles de capas hay (1, 2 y 3 = 3 niveles)
        int layerCount = Mathf.Min(top, minLayers + Mathf.FloorToInt(progress * steps));

        for (int i = 0; i < layerCount; i++)
        {
            bool isLast = i == layerCount - 1;
            bool allowUp = !upOnlyOnTop || isLast;
            order.pieces.Add(PickPiece(set, allowUp));
        }

        // Solo toppings desbloqueados (y menos probables en los primeros pedidos)
        int unlocked = ToppingsUnlockedFor(order.size);
        if (unlocked > 0 && Random.value < toppingChance * Mathf.Lerp(0.5f, 1f, progress))
            order.topping = Random.Range(0, unlocked);

        return order;
    }

    int PickPiece(CakeLayerSet set, bool allowUp)
    {
        List<int> valid = new List<int>();
        for (int i = 0; i < set.pieces.Length; i++)
            if (allowUp || set.pieces[i].type == LayerType.Down) valid.Add(i);

        if (valid.Count == 0) return 0;
        return valid[Random.Range(0, valid.Count)];
    }

    // --- Calificación ---

    int Evaluate(OrderData order)
    {
        int score = 0;

        // Tamaño equivocado: los sabores y el topping son de otro juego de piezas (los índices
        // no se pueden comparar), así que solo cuenta el número de capas. Máximo 20 → 1 estrella.
        if (cake.LockedSize != order.size)
        {
            if (cake.LayerCount == order.pieces.Count) score += 20;
            LastBaseScore = score;
            return 1;
        }

        score += 20;   // tamaño correcto
        if (cake.LayerCount == order.pieces.Count) score += 20;

        int correct = 0;
        for (int i = 0; i < order.pieces.Count; i++)
            if (i < cake.Layers.Count && cake.Layers[i].pieceIndex == order.pieces[i]) correct++;
        score += Mathf.RoundToInt(40f * correct / order.pieces.Count);

        if (cake.ToppingIndex == order.topping) score += 20;

        LastBaseScore = score;
        return score >= 90 ? 3 : score >= 60 ? 2 : 1;
    }
}