using System;

namespace Aetherwing.Godot.Core
{
    /// <summary>轻量事件总线：UI 与逻辑解耦。（从 Unity 版平移）</summary>
    public static class EventBus
    {
        /// <summary>角色数据（等级/金币/属性）发生变化。</summary>
        public static event Action CharacterChanged;
        /// <summary>背包发生变化。</summary>
        public static event Action InventoryChanged;
        /// <summary>任务列表/进度发生变化。</summary>
        public static event Action QuestsChanged;
        /// <summary>宠物列表发生变化。</summary>
        public static event Action PetsChanged;
        /// <summary>变身状态发生变化。</summary>
        public static event Action MorphChanged;

        public static void RaiseCharacterChanged() => CharacterChanged?.Invoke();
        public static void RaiseInventoryChanged() => InventoryChanged?.Invoke();
        public static void RaiseQuestsChanged() => QuestsChanged?.Invoke();
        public static void RaisePetsChanged() => PetsChanged?.Invoke();
        public static void RaiseMorphChanged() => MorphChanged?.Invoke();
    }
}
