using System;
public enum OperationType { Negative }
public sealed class Health {
 public float Current=100, CurrentMax=100; public int ChangeCalls; public Action Depleted;
 public void ChangeCurrent(float amount, OperationType operation) { ChangeCalls++; if (Current<=0) return; Current=Math.Max(0,Current-amount); if(Current==0) Depleted?.Invoke(); }
}
public sealed class Stats { public Health Health=new Health(); }
public sealed class DamageController {
 public bool IsDead; public Stats stats=new Stats(); public int SoundCalls, DamageEvents;
 private void PlayStabbedSound() { SoundCalls++; }
 private void InvokeDamageTaken(object source) { DamageEvents++; }
     public void TakeMaxDamage()
    {
        if (IsDead || stats.Health.Current <= 0f) return;

        stats.Health.ChangeCurrent(stats.Health.CurrentMax, OperationType.Negative);
        PlayStabbedSound();
        InvokeDamageTaken(null);
    }
}
public static class Program {
 private static void Require(bool value,string message) { if(!value) throw new Exception(message); }
 public static void Main() {
  var d=new DamageController(); d.stats.Health.Depleted=()=>d.IsDead=true;
  d.TakeMaxDamage();
  Require(d.IsDead && d.stats.Health.Current==0 && d.SoundCalls==1 && d.DamageEvents==1,"Initial lethal hit changed");
  for(int i=0;i<20;i++) d.TakeMaxDamage();
  Require(d.SoundCalls==1 && d.DamageEvents==1 && d.stats.Health.ChangeCalls==1,"Repeated lethal calls replay sound: "+d.SoundCalls);
  d.IsDead=false;d.stats.Health.Current=100;d.TakeMaxDamage();
  Require(d.SoundCalls==2 && d.DamageEvents==2,"Next life did not play death hit sound");
  var noLifecycle=new DamageController(); noLifecycle.TakeMaxDamage(); noLifecycle.TakeMaxDamage();
  Require(noLifecycle.SoundCalls==1,"Zero-health target without lifecycle replayed sound");
  var dead=new DamageController {IsDead=true};dead.TakeMaxDamage();
  Require(dead.SoundCalls==0 && dead.DamageEvents==0 && dead.stats.Health.ChangeCalls==0,"Already dead target had side effects");
  Console.WriteLine("PASS: lethal hit, 20 repeated calls, next life, zero health, already dead.");
 }
}
