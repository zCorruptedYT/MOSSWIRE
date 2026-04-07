using UnityEngine;
using Mosswire.Libraries;

namespace Mosswire.Core;

public class Main : MonoBehaviour
{
    private bool _lastRightStickClick;

    private void Update()
    {
        bool stick = InputLib.RightJoystickClick;
        if (stick && !_lastRightStickClick)
            RoomStatusPanel.HideRoomCode = !RoomStatusPanel.HideRoomCode;

        _lastRightStickClick = stick;
    }
}
