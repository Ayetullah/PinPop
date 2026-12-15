using System;
using UnityEngine;

namespace PinPop
{
    public struct RollPrediction
    {
        public Vector3 Point;
        public float Time;
        public bool OnTable;
        public PinTarget FirstPin;
        public bool HitObstacle;
    }

    internal sealed class BowlingTrajectory
    {
        readonly RaycastHit[] contacts = new RaycastHit[64];
        readonly Predicate<Collider> isObstacle;

        public BowlingTrajectory(Predicate<Collider> isObstacle) => this.isObstacle = isObstacle;

        public static Vector3 Velocity(Vector3 target, float power, Vector3 origin)
        {
            Vector3 direction = target-origin;
            direction.y = 0;
            power = Mathf.Clamp01(power);
            return direction.normalized*Mathf.Min(70*power,Mathf.Lerp(4,24,power));
        }

        public RollPrediction Predict(Vector3 target, float power, Vector3 origin)
        {
            Vector3 velocity = Velocity(target,power,origin);
            float speed = velocity.magnitude;
            if (speed <= 0) return new RollPrediction { Point=origin, OnTable=true };

            Vector3 direction = velocity/speed;
            float distance = DistanceToDeckEdge(origin,direction);
            PinTarget firstPin = null;
            float obstacleDistance=FirstObstacle(origin,direction,distance);
            bool hitObstacle=obstacleDistance<distance;
            distance=obstacleDistance;

            int count=Physics.SphereCastNonAlloc(origin,BowlingBall.Radius,direction,contacts,
                Mathf.Max(0,distance),~0,QueryTriggerInteraction.Ignore);
            for(int index=0;index<count;index++)
            {
                var hit=contacts[index];
                if(hit.distance>=distance)continue;
                var pin=hit.rigidbody!=null?hit.rigidbody.GetComponent<PinTarget>():null;
                if(pin==null||pin.Cleared)continue;
                distance=hit.distance;
                firstPin=pin;
                hitObstacle=false;
            }

            var point=origin+direction*Mathf.Max(0,distance);
            point.y=.035f;
            return new RollPrediction { Point=point, Time=distance/speed, OnTable=true, FirstPin=firstPin, HitObstacle=hitObstacle };
        }

        float FirstObstacle(Vector3 origin,Vector3 direction,float distance)
        {
            // Leave a contact margin at bumper corners so a grazing lane cannot
            // advertise a pin hit that the rolling ball may deflect away from.
            const float obstacleClearance=.07f;
            int count=Physics.SphereCastNonAlloc(origin,BowlingBall.Radius+obstacleClearance,
                direction,contacts,Mathf.Max(0,distance),~0,QueryTriggerInteraction.Ignore);
            for(int index=0;index<count;index++)
            {
                var hit=contacts[index];
                if(hit.distance<distance&&isObstacle(hit.collider))distance=hit.distance;
            }
            return distance;
        }

        static float DistanceToDeckEdge(Vector3 origin, Vector3 direction)
        {
            float radius=BowlingBall.Radius;
            float distance=1000;
            if (Mathf.Abs(direction.z)>.001f)
            {
                float edge=direction.z>0?BowlingLane.Back-radius:BowlingLane.Front+radius;
                distance=(edge-origin.z)/direction.z;
            }
            if (Mathf.Abs(direction.x)>.001f)
            {
                float edge=direction.x>0?BowlingLane.HalfWidth-radius:-BowlingLane.HalfWidth+radius;
                distance=Mathf.Min(distance,(edge-origin.x)/direction.x);
            }
            return distance;
        }
    }
}
