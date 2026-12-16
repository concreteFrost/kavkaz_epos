using System;
using KavkazEpos.EditorTools.RoundSimulation;

internal static class RoundSimulationChecks
{
    private static int checks;
    private static void Require(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
    }

    private static RoundSimulationSettings Settings() => new RoundSimulationSettings
    {
        Runs = 1000, BaseLevelCost = 200, QuadraticLevelCost = 15, LinearLevelCost = 40,
        Seed = 17, PlayerHealth = 100, PlayerDamagePerSecond = 10
    };

    private static RoundLocationData Location(double dropChance = 1)
    {
        var location = new RoundLocationData { Name = "Проверка", Bonfires = 1 };
        location.Items.Add(new RoundItem { Name = "Монеты", Kind = RoundItemKind.Money });
        location.Items.Add(new RoundItem { Name = "Предмет", Kind = RoundItemKind.Item });
        var loot = new RoundLootSource { Name = "Находка" };
        loot.Drops.Add(new RoundDrop { ItemIndex = 0, Minimum = 3, Maximum = 3, Chance = 1 });
        location.Sources.Add(loot);
        var enemy = new RoundLootSource
        {
            Name = "Враг", IsEnemy = true, IsBoss = false, Experience = 200,
            Combat = new RoundEnemyCombat { Health = 20, DodgeChance = 0 }
        };
        enemy.Combat.Attacks.Add(new RoundEnemyAttack { Name = "Обычный удар", Damage = 1, Duration = 1 });
        enemy.Drops.Add(new RoundDrop { ItemIndex = 0, Minimum = 7, Maximum = 7, Chance = 1 });
        enemy.Drops.Add(new RoundDrop { ItemIndex = 1, Minimum = 1, Maximum = 3, Chance = dropChance });
        location.Sources.Add(enemy);
        return location;
    }

    private static void Invalid(Action action, string message)
    {
        bool threw = false;
        try { action(); } catch (ArgumentException) { threw = true; }
        Require(threw, message);
    }

    public static void Main()
    {
        var location = Location();
        var settings = Settings();
        settings.StartMoney = 20;
        var result = RoundSimulationEngine.Run(location, settings);
        Require(result.MoneyFound.Mean == 10 && result.MoneyLeft.Mean == 30, "Неверны монеты.");
        Require(result.Deaths.Mean == 0 && result.CompletionChance == 1, "Слабый противник ошибочно смертелен.");
        Require(result.Experience.Mean == 200 && result.Level.Mean == 1, "Неверны опыт и уровень.");
        Require(result.Items[1].Low == 1 && result.Items[1].High == 3, "Верхняя граница количества не включена.");

        var attrition = Location();
        attrition.Sources[1].Combat.Attacks[0].Damage = 60;
        attrition.Sources.Add(attrition.Sources[1]);
        Require(RoundSimulationEngine.Run(attrition, Settings()).Deaths.Mean == 1, "Потерянное здоровье сбрасывается между боями.");
        attrition.Sources[1].Experience = 215;
        Require(RoundSimulationEngine.Run(attrition, Settings()).Deaths.Mean == 0, "Повышение уровня не восстановило здоровье.");

        location.Sources[1].Combat.Attacks[0].Damage = 200;
        var lethal = RoundSimulationEngine.Run(location, Settings());
        Require(lethal.Deaths.Mean == 10 && lethal.CompletionChance == 0, "Урон врага не влияет на смерти.");
        Require(lethal.MoneyFound.Mean == 3 && lethal.Experience.Mean == 0 && lethal.Items[1].Mean == 0, "За непобеждённого врага выданы награды.");
        Require(lethal.EnemyDeathMeans[1] == 10 && lethal.EnemyFailureChances[1] == 1, "Не определён опасный враг.");
        Require(RoundOverallAssessment.Build(location, lethal).Warning, "Общая оценка не предупредила о непроходимом бое.");
        settings = Settings();
        settings.PlayerDamagePerSecond = 100;
        Require(RoundSimulationEngine.Run(location, settings).Deaths.Mean == 0, "Урон героя не влияет на выживание.");
        settings = Settings();
        settings.PlayerHealth = 1000;
        Require(RoundSimulationEngine.Run(location, settings).Deaths.Mean == 0, "Здоровье героя не влияет на выживание.");

        location = Location();
        location.Sources[1].Experience = 0;
        location.Sources[1].Combat.Attacks[0].Damage = 150;
        settings = Settings();
        settings.PlayerStatsAtLevel = level => new RoundPlayerCombat(100 * level, 10);
        Require(RoundSimulationEngine.Run(location, settings).Deaths.Mean == 10, "Исходный уровень ошибочно пережил смертельный удар.");
        settings.StartLevel = 2;
        Require(RoundSimulationEngine.Run(location, settings).Deaths.Mean == 0, "Начальный уровень не повысил здоровье.");
        settings.PlayerStatsAtLevel = level => new RoundPlayerCombat(100, 10 * level);
        Require(RoundSimulationEngine.Run(location, settings).Deaths.Mean == 0, "Начальный уровень не повысил урон.");

        location.Sources[0].Experience = 215;
        location.Sources[1].Combat.Health = 30;
        location.Sources[1].Combat.Attacks[0].Damage = 110;
        settings.StartLevel = 1;
        settings.PlayerStatsAtLevel = level => new RoundPlayerCombat(100 * level, 10 * level);
        var growing = RoundSimulationEngine.Run(location, settings);
        Require(growing.Level.Mean == 2 && growing.Deaths.Mean == 0, "Повышение уровня внутри прогона не усилило здоровье и урон.");
        location.Sources[1].Combat.Attacks[0].Damage = 150;
        location.Sources.Add(location.Sources[1]);
        var revived = RoundSimulationEngine.Run(location, settings);
        Require(revived.Deaths.Mean == 1 && revived.CompletionChance == 1, "После смерти здоровье восстановлено до максимума старого уровня.");
        Require(settings.PlayerHealth == 100 && settings.PlayerDamagePerSecond == 10 && settings.StartLevel == 1,
            "Прогон изменил исходные характеристики следующих прогонов.");
        Require(RoundSimulationEngine.Run(location, settings).Deaths.Mean == revived.Deaths.Mean,
            "Повторный расчёт с прокачкой не воспроизводится.");
        settings.PlayerStatsAtLevel = level => new RoundPlayerCombat(level == 1 ? 100 : double.NaN, 10);
        Invalid(() => RoundSimulationEngine.Run(location, settings), "Некорректные характеристики нового уровня приняты.");

        location = Location();
        location.Sources[1].Combat.Health = 100;
        location.Sources[1].Combat.Attacks[0].Damage = 20;
        var fast = RoundSimulationEngine.Run(location, Settings());
        location.Sources[1].Combat.Attacks[0].Duration = 20;
        Require(fast.Deaths.Mean > 0 && RoundSimulationEngine.Run(location, Settings()).Deaths.Mean == 0, "Темп атак не влияет на выживание.");
        location.Sources[1].Combat.Attacks[0].Damage = 200;
        location.Sources[1].Combat.Attacks[0].FirstHitDelay = 0.1;
        Require(RoundSimulationEngine.Run(location, Settings()).Deaths.Mean > 0, "Урон ошибочно отложен до окончания всей анимации.");

        location = Location();
        location.Sources[1].Combat.Attacks.Add(new RoundEnemyAttack { Name = "Мощная атака", Damage = 200, Duration = 1 });
        settings = Settings();
        settings.Runs = 20000;
        var mixed = RoundSimulationEngine.Run(location, settings);
        Require(mixed.Deaths.Mean > 0.95 && mixed.Deaths.Mean < 1.05, "Вероятности атак или повторных попыток искажены.");
        var again = RoundSimulationEngine.Run(location, settings);
        Require(mixed.Deaths.Mean == again.Deaths.Mean && mixed.MoneyFound.Mean == again.MoneyFound.Mean, "Результат не воспроизводится.");
        location.Sources[1].Combat.DodgeChance = 0.9;
        Require(RoundSimulationEngine.Run(location, Settings()).Deaths.Mean > mixed.Deaths.Mean, "Уклонение врага не увеличивает опасность.");

        location = Location();
        location.Sources[1].Combat.Attacks[0].Effects.Add(new RoundAttackEffect { Key = "burn", DamagePerSecond = 200, Duration = 10 });
        Require(RoundSimulationEngine.Run(location, Settings()).Deaths.Mean > 0, "Периодический урон не влияет на смерти.");

        location = Location();
        location.Sources[1].Combat.Attacks[0].Damage = 0;
        var special = new RoundEnemyAttack { Name = "Спецатака", Damage = 200, Duration = 0.1, Interval = 0.5, MinimumHealthFraction = 0, MaximumHealthFraction = 1, Repeat = false };
        location.Sources[1].Combat.Specials.Add(special);
        Require(RoundSimulationEngine.Run(location, Settings()).Deaths.Mean > 0, "Спецатака босса не влияет на смерти.");
        special.MaximumHealthFraction = 0.01;
        Require(RoundSimulationEngine.Run(location, Settings()).Deaths.Mean == 0, "Спецатака сработала вне своей фазы.");

        location = Location();
        location.Sources[1].Combat.Health = 100;
        location.Sources[1].Combat.Attacks[0].Damage = 30;
        location.Sources[1].Combat.Attacks[0].Uses = 1;
        Require(RoundSimulationEngine.Run(location, Settings()).Deaths.Mean == 0, "Конечные заряды заклинания не исчерпаны.");
        location.Sources[1].Combat.Attacks[0].Uses = -1;
        Require(RoundSimulationEngine.Run(location, Settings()).Deaths.Mean > 0, "Неограниченные атаки не продолжаются.");

        location = Location(0);
        Require(RoundSimulationEngine.Run(location, Settings()).Items[1].ZeroChance == 1, "Нулевой шанс дал награду.");
        settings = Settings();
        settings.Runs = 50000;
        var probabilistic = RoundSimulationEngine.Run(Location(0.25), settings);
        Require(Math.Abs(probabilistic.Items[1].Mean - 0.5) < 0.02 && Math.Abs(probabilistic.Items[1].ZeroChance - 0.75) < 0.01, "Искажена вероятность дропа.");

        location = Location();
        location.Sources[1].Experience = 600;
        var progression = RoundSimulationEngine.Run(location, Settings());
        Require(progression.Level.Mean == 3 && progression.RemainingExperience.Mean == 85, "Неверны переходы нескольких уровней.");
        location.Sources[1].Combat.Incomplete = true;
        Require(RoundOverallAssessment.Build(location, progression).Headline.Contains("неполная"), "Неподдерживаемые способности скрыты в общей оценке.");
        location.Sources[1].Combat.Error = "Нет атак";
        Invalid(() => RoundSimulationEngine.Run(location, Settings()), "Неполные данные ошибочно дали нулевые смерти.");
        location = Location();
        location.Sources[1].Combat = null;
        Invalid(() => RoundSimulationEngine.Run(location, Settings()), "Отсутствие боевой модели проигнорировано.");
        settings = Settings();
        settings.PlayerDamagePerSecond = 0;
        Invalid(() => RoundSimulationEngine.Run(Location(), settings), "Нулевой урон героя принят.");
        settings = Settings();
        settings.StartExperience = 215;
        Invalid(() => RoundSimulationEngine.Run(Location(), settings), "Некорректный остаток опыта принят.");
        bool cancelled = false;
        try { RoundSimulationEngine.Run(Location(), Settings(), run => run == 2); }
        catch (OperationCanceledException) { cancelled = true; }
        Require(cancelled, "Отмена не остановила расчёт.");
        Console.WriteLine("PASS: " + checks + " checks; enemy damage, tempo, power attacks, spells, charges, phases, effects, automatic deaths, rewards, progression, overall assessment, missing data.");
    }
}
