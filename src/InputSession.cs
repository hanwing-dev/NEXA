using System;
using System.Drawing;
namespace NEXA {
// Pure gesture ownership and tap classification; no Win32 calls or clocks in tests.
public sealed class InputSession {
 public int MaxDistance{get{return distance;}}public bool Held {get;private set;} public bool Canceled {get;private set;}
 Point origin; double began; int distance; bool interacted;
 public void Begin(Point point,double now){origin=point;began=now;distance=0;interacted=false;Canceled=false;Held=true;}
 public void Move(Point point){distance=Math.Max(distance,Math.Max(Math.Abs(point.X-origin.X),Math.Abs(point.Y-origin.Y)));}
 public void Interact(){interacted=true;}
 public void Cancel(){if(Held)Canceled=true;}
 public bool End(Point point,double now,bool replay,int maxDistance,int maxMilliseconds){if(!Held)return false;Move(point);Held=false;return replay&&!Canceled&&!interacted&&distance<=maxDistance&&now>=began&&now-began<=maxMilliseconds;}
}
public static class MouseReplay {
 // Retry only the release after a partially accepted batch. Never repeat a down.
 public static bool Click(N.Input[] inputs,Func<N.Input[],uint> send){uint sent=send(inputs);if(sent==2)return true;if(sent==1)send(new[]{inputs[1]});return false;}
}
}
