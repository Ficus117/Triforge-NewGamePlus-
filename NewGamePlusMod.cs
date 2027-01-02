using Triforge.Api;

namespace NewGamePlus;

/// <summary>Once Ganon is beaten, the adventure begins again with all of Link's items, against stronger enemies.</summary>
public sealed class NewGamePlusMod : Mod
{
    public override string Id => "NewGamePlus";
    public override string Name => "New Game +";
    public override Version Version => new(0, 3, 10);
    public override string Author => "Ficus117";
    public override string Description =>
        "Restarts a finished game file from the beginning with all items, equipment and hearts kept. Enemies have more health, speed and " +
        "damage. The cannon soldiers that the original game never places are added. Bosses have more health and enrage after a time limit. " +
        "Items found again gain upgrade levels, listed on a page of the item menu. To start, open a file in which Ganon is beaten.";

    private BossFights _bosses;
    private Wisdom.WisdomTrial _wisdom;

    public override void LoadServer(ModServer server) { }    // each player's own adventure: nothing shared

    // What changes is put in the game file at once (Adventure). A boss's fight is for saved states: a file opened anew has none.
    public override void OnSaving(ModFileData data)
    {
        _bosses?.Keep(data);
        _wisdom?.Keep();
        TrialOfCourage.Current?.Keep(data);
    }

    public override void Load(ModContext context)
    {
        GameSave.Log = context.Log;
        var adventure = new Adventure(context.FileData);
        var treasury = new Treasury(context.FileData, adventure);
        var grapple = new Grapple(treasury);
        var buttons = new ItemButtons();
        var might = new Might(treasury, adventure, grapple, buttons);
        var givers = new Givers(adventure, treasury);
        var uncle = new Uncle(adventure);
        var modifiers = new Modifiers(context, adventure, treasury);
        var elites = new Elites(adventure, modifiers, context.LoadImage("Content/call.png"), context.LoadImage("Content/spark.png"));
        var bosses = _bosses = new BossFights(adventure, might);
        var hearts = new YellowHearts(adventure);
        var cannoneers = new Cannoneers(adventure, context.Log);
        var parry = new Parry(treasury);
        var boots = new SureFeet(treasury);
        var grip = new KingsGrip(treasury);
        var pearl = new WardingPearl(treasury);
        var gates = new Gates(adventure, context.Settings);
        var bombchus = new Bombchus(treasury, context.LoadImage("Content/bombchu.png", 16, 16));
        var hammer = new SmithHammer(treasury, context.LoadImage("Content/spark.png"));
        var boomerang = new GreenBoomerang(treasury);
        var shots = new Shots(treasury);
        var lantern = new Lantern(treasury, context.FileData, new OpenDungeonsLamp(context.Log),
            context.LoadImage("Content/light.png"), context.LoadImage("Content/dark.png"));
        _ = new GreenItems(treasury, context.Log);
        var mirror = new MirrorBothWays(treasury, gates);
        var bottles = new DoubleBottles(treasury, context.FileData, context.LoadImage("Content/two.png"));
        var crossroads = new Crossroads(adventure, gates, context.FileData, context.Settings);
        var testing = new Testing(adventure, treasury, modifiers, context.FileData, context.Settings);    // (to be taken out before the release: Testing)
        var trialHeart = context.RegisterSprite(new TrialHeart());    // (for the trials: each is made with it)
        var courage = new TrialOfCourage(context, adventure, trialHeart);
        var wisdom = _wisdom = new Wisdom.WisdomTrial(context, adventure, trialHeart);
        var crypt = new Power.Crypt(context, adventure, treasury, trialHeart);
        Letters.Add();
        gates.SetRules();
        treasury.Changed += bottles.Read;
        adventure.Changed += treasury.Read;
        adventure.Changed += lantern.Read;
        adventure.Changed += hearts.Forget;
        adventure.Changed += wisdom.Forget;
        Game.Events.Game.FileStarted.Subscribe(_ =>
        {
            Words.Forget();
            wisdom.Forget();
            cannoneers.MakeReady();
            adventure.Repair();
            adventure.Read();
            testing.FileOpened();
            crossroads.FileOpened();
            courage.Paint();
        });
        Game.Events.Game.ModuleChanged.Subscribe(change =>
        {
            if (change.Current == GameModule.TriforceRoom) adventure.Win();
            else if (change.Current == GameModule.FileSelect) Counters.LetGo();
        });
        Game.Events.Game.StateLoaded.Subscribe(_ =>
        {
            Words.Forget();
            wisdom.Forget();
            elites.Forget();
            bosses.GoOn(context.FileData);
            parry.Forget();
            bombchus.Forget();
            hammer.Forget();
            grapple.Forget();
            shots.Forget();
            boomerang.Forget();
            cannoneers.MakeReady();
            adventure.Read();
            crypt.GoOn();
            grip.Forget();
        });
        context.AddMenu("New Game +", crossroads.Page);
        context.AddMenu("New Game + testing", testing.Page);
        context.AddMenu("New Game + testing: trials", testing.TrialsPage);
        Game.Items.Inventory.AddPage(new TreasurePage(adventure, treasury));
        var fileSelect = new FileSelect(context.FileData);
        Game.Events.World.RoomEntered.Subscribe(_ => bosses.End());
        Game.Ui.Hud.Add("NewGamePlus.Boss", "Boss health", p =>
        {
            bosses.Draw(p);
            crypt.DrawBar(p);
        });
        Game.Events.Player.ItemGiving.Subscribe(givers.Giving);
        Game.Events.Player.ItemGiving.Subscribe(crypt.Giving);
        Game.Events.Player.ItemGiving.Subscribe(treasury.Giving);
        Game.Events.Player.ItemGiving.Subscribe(hearts.Giving);
        Game.Events.Sprites.Loading.Subscribe(givers.Loading);
        Game.Events.Sprites.Loading.Subscribe(cannoneers.Loading);
        Game.Events.Sprites.Spawned.Subscribe(elites.Appeared);
        Game.Events.Sprites.Spawned.Subscribe(uncle.Appeared);
        Game.Events.Sprites.Damaging.Subscribe(hit =>
        {
            might.Striking(hit);
            bosses.Struck(hit);
            crypt.Struck(hit);
        });
        Game.Events.Player.Damaging.Subscribe(hit =>
        {
            elites.Strikes(hit);
            bosses.Strikes(hit);
            crypt.Strikes(hit);
            might.Struck(hit);
            pearl.Struck(hit);
        });
        Game.Statuses.Giving.Subscribe(pearl.Giving);
        Game.Events.Player.PushedBack.Subscribe(boots.PushedBack);
        Game.Events.Player.ShieldStopped.Subscribe(parry.ShieldStopped);
        buttons.When(ItemButtons.Flute, gates.UsingFlute);
        buttons.When(ItemButtons.Bombs, bombchus.Using);
        buttons.When(ItemButtons.Mirror, mirror.Using);
        Game.Events.Input.Read.Subscribe(buttons.InputRead, HandlerOrder.Last);    // (what other mods make of the buttons counts)
        Game.Events.Input.Read.Subscribe(grapple.InputRead);
        Game.Events.Text.Showing.Subscribe(givers.TextShowing);
        Game.Events.Text.Showing.Subscribe(treasury.TextShowing);
        Game.Events.Text.Showing.Subscribe(bosses.TextShowing);
        Game.Rules.World.SmithsGive = givers.SmithsGive;
        Game.Events.Frame.Starting.Subscribe(_ =>
        {
            givers.FrameStarting();
            gates.FrameStarting();
            might.FrameStarting();
            pearl.FrameStarting();
            mirror.FrameStarting();
        });
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            givers.FrameEnded();
            givers.Update();
            uncle.Update();
            elites.Update();
            hearts.Update();
            bosses.Update();
            crypt.Update();
            Revival.Update();
            boots.Update();
            grip.Update();
            pearl.Update();
            parry.Update();
            bombchus.Update();
            hammer.Update();
            boomerang.Update();
            shots.Update();
            grapple.Update();
            bottles.Update();
            courage.Update();
            Words.FrameEnded();
            wisdom.Update();
            fileSelect.Draw();
        });
        Game.Events.Frame.Ended.Subscribe(_ => lantern.Update(), HandlerOrder.Last);    // (over the light other mods make)
    }
}
