namespace Domain.ValueObjects
{
    // Base class for entities (provides Id).
    public abstract class Entity
    {
        public Guid Id { get; protected set; }

        protected Entity()
        {
            Id = Guid.NewGuid();
        }

        public override bool Equals(object? obj)
            => obj is Entity other && Id == other.Id;

        public override int GetHashCode()
            => Id.GetHashCode();
    }

    // Base class for aggregate roots.
    public abstract class Aggregateroot : Entity
    {

    }
}
