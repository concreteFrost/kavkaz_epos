using System.Collections.Generic;

namespace KavkazEpos.EditorTools.RoundSimulation
{
    internal sealed class RoundOverallAssessment
    {
        public string Headline;
        public bool Warning;
        public readonly List<string> Reasons = new List<string>();

        public static RoundOverallAssessment Build(RoundLocationData location, RoundSimulationResult result)
        {
            var assessment = new RoundOverallAssessment();
            bool hasEnemies = false;
            bool incomplete = false;
            var dangerous = new List<int>();
            for (int i = 0; i < location.Sources.Count; i++)
            {
                var source = location.Sources[i];
                if (!source.IsEnemy) continue;
                hasEnemies = true;
                incomplete |= source.Combat == null || source.Combat.Incomplete;
                if (result.EnemyDeathMeans[i] > 0 || result.EnemyFailureChances[i] > 0) dangerous.Add(i);
            }
            dangerous.Sort((a, b) => result.EnemyDeathMeans[b].CompareTo(result.EnemyDeathMeans[a]));
            if (!hasEnemies) assessment.Headline = "Недостаточно данных для оценки боёв";
            else if (result.CompletionChance < 1)
            {
                assessment.Headline = "Есть тяжёлые или непроходимые столкновения";
                assessment.Warning = true;
                assessment.Reasons.Add($"Все выбранные враги побеждены в {result.CompletionChance:P1} прогонов. Неудача означает достижение лимита попыток.");
            }
            else if (result.Deaths.Mean > 0)
            {
                assessment.Headline = "Проходимо, но есть опасные столкновения";
                assessment.Warning = true;
            }
            else assessment.Headline = "Проходимо в грубой модели";
            if (hasEnemies) assessment.Reasons.Add($"Расчётные смерти: в среднем {result.Deaths.Mean:0.##}; обычный диапазон {result.Deaths.Low}–{result.Deaths.High}.");
            for (int i = 0; i < dangerous.Count && i < 3; i++)
            {
                int index = dangerous[i];
                assessment.Reasons.Add($"{location.Sources[index].Name}: {result.EnemyDeathMeans[index]:0.##} смертей в среднем, неудача {result.EnemyFailureChances[index]:P1}.");
            }
            if (incomplete)
            {
                assessment.Warning = true;
                assessment.Headline += " — оценка неполная";
                assessment.Reasons.Add("Часть способностей не поддерживается. Они перечислены в замечаниях; их отсутствие в расчёте не означает отсутствие опасности.");
            }
            if (result.MoneyFound.Mean == 0) assessment.Reasons.Add("Денежные награды не получены: проверьте размещение монет и дроп.");
            if (result.Experience.Mean == 0 && hasEnemies) assessment.Reasons.Add("Опыт за бои не получен: проверьте награды и возможность победить врагов.");
            assessment.Reasons.Add("Избыток и дефицит наград относительно замысла не оцениваются: нормы баланса из Google Sheets ещё не подключены.");
            return assessment;
        }
    }
}
