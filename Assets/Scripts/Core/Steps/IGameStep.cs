// A single sequential unit of user interaction or blocked game flow in the queue.
public interface IGameStep
{
    void Execute(GameManager gameManager);
}
