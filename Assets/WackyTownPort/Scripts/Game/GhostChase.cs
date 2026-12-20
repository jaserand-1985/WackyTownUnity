using System;
using UnityEngine;

namespace WackyTown.Game
{
    // The Hollow's ghosts that chase the car. A ghost that the car runs into starts to hunt it, as the Fuzz do: it floats after the car
    // at about the car's speed and moans now and then (the sound). The horn scares the hunters off, so they flee and then drift back home.
    // A hunt ends after a while, or when the car gets far away, and a ghost that has just gone home leaves the car alone for a few seconds.
    // The ghosts do nothing to the car: this class only says where each one is. Positions are in Unity's frame, where z is north.
    public sealed class GhostChase
    {
        public enum State { Home, Chase, Flee, Return }

        public const float HitReach = 3.0f;     // metres across the ground: how near the car must come to a ghost
        public const float HitBelow = 1.0f;     // how far below the ghost the car's base may be and still count as a hit
        public const float HitAbove = 5.5f;     // and how far above the car the ghost may float
        public const float ChaseTime = 14f;     // seconds a hunt lasts
        public const float FleeTime = 2.4f;     // seconds a scared ghost flees
        public const float MoanEvery = 3.2f;    // seconds between one hunter's moans
        public const float GiveUpRange = 160f;  // metres: a hunter this far from the car stops hunting
        public const float Cooldown = 4f;       // seconds a ghost that has just gone home ignores the car

        readonly State[] state;
        readonly Vector3[] pos, away;
        readonly float[] timer, moan, cool;

        public GhostChase(int count)
        {
            state = new State[count];
            pos = new Vector3[count];
            away = new Vector3[count];
            timer = new float[count];
            moan = new float[count];
            cool = new float[count];
        }

        public State StateOf(int i) => state[i];
        public Vector3 PositionOf(int i) => pos[i];

        public void Reset()
        {
            for (int i = 0; i < state.Length; i++)
            {
                state[i] = State.Home;
                timer[i] = 0f;
                moan[i] = 0f;
                cool[i] = 0f;
            }
        }

        // The horn: every hunter flees, away from the car and a little upward.
        public void Startle(Vector3 car)
        {
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] != State.Chase) continue;
                Vector3 offset = pos[i] - car;
                offset.y = 0.6f;
                away[i] = offset.normalized;
                timer[i] = FleeTime;
                state[i] = State.Flee;
            }
        }

        // The car is in the ghost's column: near across the ground, and the ghost is at about the car's height or a little above it.
        public static bool InColumn(Vector3 ghost, Vector3 car)
        {
            float dx = ghost.x - car.x, dz = ghost.z - car.z, dy = ghost.y - car.y;
            return dx * dx + dz * dz < HitReach * HitReach && dy > -HitBelow && dy < HitAbove;
        }

        // One frame. home is where each ghost floats now, with no scare. car is the car's base, forward its nose and speed its speed in
        // metres a second. Returns the number of moans to sound this frame (at most two).
        public int Update(float dt, Vector3 car, Vector3 forward, float speed, Vector3[] home)
        {
            int sounds = 0;
            float chaseSpeed = Math.Max(14f, speed * 0.98f + 2f);
            Vector3 hover = car - forward * 3.5f + Vector3.up * 2.6f; // trailing the car, as a cop does
            for (int i = 0; i < state.Length; i++)
            {
                cool[i] = Math.Max(0f, cool[i] - dt);
                switch (state[i])
                {
                    case State.Home:
                        pos[i] = home[i];
                        if (cool[i] <= 0f && InColumn(home[i], car))
                        {
                            state[i] = State.Chase;
                            timer[i] = ChaseTime;
                            moan[i] = MoanEvery;
                            sounds++;
                        }
                        break;
                    case State.Chase:
                        timer[i] -= dt;
                        moan[i] -= dt;
                        pos[i] = Toward(pos[i], hover, chaseSpeed * dt);
                        if (moan[i] <= 0f)
                        {
                            moan[i] = MoanEvery;
                            sounds++;
                        }
                        if (timer[i] <= 0f || Vector3.Distance(pos[i], car) > GiveUpRange) state[i] = State.Return;
                        break;
                    case State.Flee:
                        timer[i] -= dt;
                        pos[i] += away[i] * (16f * dt);
                        if (timer[i] <= 0f) state[i] = State.Return;
                        break;
                    case State.Return:
                        pos[i] = Toward(pos[i], home[i], 18f * dt);
                        if (Vector3.Distance(pos[i], home[i]) < 0.6f)
                        {
                            state[i] = State.Home;
                            cool[i] = Cooldown;
                        }
                        break;
                }
            }
            return Math.Min(sounds, 2);
        }

        // Steps from one point toward another, by at most step metres.
        static Vector3 Toward(Vector3 from, Vector3 to, float step)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len <= step) return to;
            return from + d * (step / len);
        }
    }
}
