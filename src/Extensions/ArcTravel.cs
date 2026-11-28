using System;
namespace NEXA {
// One arc follows the shortest route. Retargeting preserves position; fast retargets catch up without reverse drift.
public sealed class ArcTravel {
 public const double Duration=72,FastDuration=36;
 public double ActiveDuration{get;private set;}
 double lastTarget=Double.NegativeInfinity;
 double start,from,to,initialVelocity,spanFrom,spanTo;
 public double Angle{get;private set;}public double Span{get;private set;}public double Velocity{get;private set;}public bool Running{get;private set;}
 public ArcTravel(double angle,double span){Angle=angle;Span=span;}
 public static double Delta(double target,double current){double value=(target-current)%(Math.PI*2);if(value>Math.PI)value-=Math.PI*2;if(value< -Math.PI)value+=Math.PI*2;return value;}
 public void Go(double angle,double span,double now,bool animate){bool interrupted=Running;Sample(now);from=Angle;double delta=Delta(angle,Angle);to=Angle+delta;ActiveDuration=interrupted||now-lastTarget<90||Math.Abs(delta)>Math.PI/2?FastDuration:Duration;lastTarget=now;initialVelocity=Velocity;if(initialVelocity*delta<0)initialVelocity=0;double maximum=3*Math.Abs(delta)/ActiveDuration;initialVelocity=Math.Sign(initialVelocity)*Math.Min(Math.Abs(initialVelocity),maximum);Velocity=initialVelocity;spanFrom=Span;spanTo=span;start=now;Running=animate;if(!animate){Angle=to;Span=span;Velocity=0;}}
 public void Sample(double now){if(!Running)return;double t=Math.Max(0,Math.Min(1,(now-start)/ActiveDuration)),t2=t*t,t3=t2*t;Angle=(2*t3-3*t2+1)*from+(t3-2*t2+t)*ActiveDuration*initialVelocity+(-2*t3+3*t2)*to;Velocity=((6*t2-6*t)*from+(3*t2-4*t+1)*ActiveDuration*initialVelocity+(-6*t2+6*t)*to)/ActiveDuration;Span=spanFrom+(spanTo-spanFrom)*t2*(3-2*t);if(t>=1){Angle=to;Span=spanTo;Velocity=0;Running=false;}}
}
}
