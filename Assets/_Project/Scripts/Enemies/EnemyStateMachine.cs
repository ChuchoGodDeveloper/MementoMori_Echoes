using System;

namespace MementoMori.Enemies
{
    public enum EnemyStateId
    {
        Idle = 0,
        Patrol = 1,
        Chase = 2,
        Telegraph = 3,
        Attack = 4,
        Recover = 5,
        Stagger = 6,
        Dead = 7
    }

    /// <summary>
    /// Máquina de estados pura en C# para enemigos 2D, testeable sin escena.
    /// </summary>
    public class EnemyStateMachine
    {
        public EnemyStateId CurrentState { get; private set; } = EnemyStateId.Idle;
        public EnemyStateId PreviousState { get; private set; } = EnemyStateId.Idle;
        public float StateElapsedTime { get; private set; } = 0f;

        public event Action<EnemyStateId, EnemyStateId> OnStateChanged;

        public bool ChangeState(EnemyStateId nextState)
        {
            if (CurrentState == nextState) return false;
            if (CurrentState == EnemyStateId.Dead) return false;

            PreviousState = CurrentState;
            CurrentState = nextState;
            StateElapsedTime = 0f;
            OnStateChanged?.Invoke(PreviousState, CurrentState);
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            StateElapsedTime += deltaTime;
        }

        public void ResetStateMachine(EnemyStateId initialState = EnemyStateId.Idle)
        {
            EnemyStateId prev = CurrentState;
            PreviousState = prev;
            CurrentState = initialState;
            StateElapsedTime = 0f;
            if (prev != initialState)
            {
                OnStateChanged?.Invoke(prev, CurrentState);
            }
        }
    }
}
