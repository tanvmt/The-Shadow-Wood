namespace TheShadowWood.Environment.Doors
{
    public sealed class DoorLogic
    {
        public DoorLogic(DoorState initial)
        {
            State = initial;
        }

        public DoorState State { get; private set; }

        public DoorTransition Interact(bool hasKey)
        {
            switch (State)
            {
                case DoorState.Locked:
                    return hasKey ? Unlock() : DoorTransition.LockHeld;
                case DoorState.Open:
                    return Close();
                default:
                    return Open();
            }
        }

        // Scripts may open or set ajar a locked door without a key.
        public DoorTransition Open()
        {
            if (State == DoorState.Open)
            {
                return DoorTransition.None;
            }

            State = DoorState.Open;
            return DoorTransition.Opened;
        }

        public DoorTransition Close()
        {
            if (State == DoorState.Closed || State == DoorState.Locked)
            {
                return DoorTransition.None;
            }

            State = DoorState.Closed;
            return DoorTransition.Closed;
        }

        public DoorTransition Unlock()
        {
            if (State != DoorState.Locked)
            {
                return DoorTransition.None;
            }

            State = DoorState.Closed;
            return DoorTransition.Unlocked;
        }

        public DoorTransition SetAjar()
        {
            if (State == DoorState.Open || State == DoorState.Ajar)
            {
                return DoorTransition.None;
            }

            State = DoorState.Ajar;
            return DoorTransition.LeftAjar;
        }
    }
}
