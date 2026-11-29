using UnityEngine;

public interface IFootstepProvider
{
    event System.Action<IFootstepProvider, Vector3> FootstepOccurred;
}
