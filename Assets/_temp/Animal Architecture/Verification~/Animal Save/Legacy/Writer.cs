using System;using System.IO;using System.Runtime.Serialization.Formatters.Binary;
[Serializable] public class CharacterStatsData {public float currentHealth;}
[Serializable] public class SavedEffectData {public string effectId; public float duration;}
class Writer {static void Main(string[] args){AppContext.SetSwitch("System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization",true);var state=new CharactersState();state.enemyStates.Add(new EnemyState{enemyId="legacy-enemy",statsData=new CharacterStatsData{currentHealth=80}});using(var f=File.Create(args[0]))new BinaryFormatter().Serialize(f,state);Console.WriteLine("Legacy schema save written");}}
