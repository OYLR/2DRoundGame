# 技能系统配置表设计

## TbSkill 配置表字段

### 基础字段
| 字段名 | 类型 | 说明 | 示例 |
|-------|------|------|------|
| Id | int | 技能唯一标识 | 10001 |
| Name | string | 技能名称 | "火球术" |
| Desc | string | 技能描述 | "向目标发射火球，造成魔法伤害" |
| SkillType | string | 技能类型（对应 Behavior 类名） | "NormalDamage" |

### 伤害相关字段
| 字段名 | 类型 | 说明 | 示例 |
|-------|------|------|------|
| BaseDamage | int | 基础伤害值 | 100 |
| DamageType | int | 伤害类型（1=物理，2=魔法） | 2 |

### Buff 相关字段
| 字段名 | 类型 | 说明 | 示例 |
|-------|------|------|------|
| TargetBuffIds | int[] | 给目标添加的 Buff ID 列表 | [1001, 1002] |
| SelfBuffIds | int[] | 给自己添加的 Buff ID 列表 | [2001] |

### 特殊效果字段
| 字段名 | 类型 | 说明 | 示例 |
|-------|------|------|------|
| SkillParams | int[] | 技能参数数组（用于配置特殊效果） | [5000] |

## SkillType 与 Behavior 映射关系

系统通过 `SkillType` 字段自动查找对应的 Behavior 类：
- **规则**：`{SkillType}SkillBehavior`
- **命名空间**：`GameLogic.Skill.Behaviors`

| SkillType | Behavior 类名 | 说明 |
|-----------|--------------|------|
| NormalDamage | NormalDamageSkillBehavior | 普通伤害技能 |
| LifeSteal | LifeStealSkillBehavior | 吸血技能 |
| Heal | HealSkillBehavior | 治疗技能 |

## SkillParams 使用说明

`SkillParams` 是一个 int 数组，用于配置技能的特殊效果参数。不同的 Behavior 会读取不同的参数。

### NormalDamageSkillBehavior
- 不使用 SkillParams

### LifeStealSkillBehavior
- `SkillParams[0]`：吸血比例（万分比）
  - 例如：5000 表示 50%（造成 100 伤害，恢复 50 生命）
  - 例如：3000 表示 30%（造成 100 伤害，恢复 30 生命）

### HealSkillBehavior
- `SkillParams[0]`：魔法攻击力加成系数（万分比）
  - 治疗量 = BaseDamage + 施法者魔法攻击力 * 系数 / 10000
  - 例如：5000 表示 50% 魔法攻击力加成

## 配置示例

### 示例1：普通物理攻击
```json
{
    "Id": 10001,
    "Name": "普通斩击",
    "Desc": "挥动武器进行普通攻击",
    "SkillType": "NormalDamage",
    "BaseDamage": 50,
    "DamageType": 1,
    "TargetBuffIds": [],
    "SelfBuffIds": [],
    "SkillParams": []
}
```

### 示例2：带中毒效果的攻击
```json
{
    "Id": 10002,
    "Name": "毒刃攻击",
    "Desc": "攻击敌人并施加中毒效果",
    "SkillType": "NormalDamage",
    "BaseDamage": 30,
    "DamageType": 1,
    "TargetBuffIds": [1001],  // 中毒 Buff
    "SelfBuffIds": [],
    "SkillParams": []
}
```

### 示例3：吸血攻击（50% 吸血）
```json
{
    "Id": 10003,
    "Name": "生命汲取",
    "Desc": "攻击敌人并吸取 50% 的伤害作为生命值",
    "SkillType": "LifeSteal",
    "BaseDamage": 80,
    "DamageType": 2,
    "TargetBuffIds": [],
    "SelfBuffIds": [],
    "SkillParams": [5000]  // 50% 吸血比例
}
```

### 示例4：治疗术
```json
{
    "Id": 10004,
    "Name": "治疗术",
    "Desc": "恢复目标 100 + 魔法攻击力 * 80% 的生命值",
    "SkillType": "Heal",
    "BaseDamage": 100,  // 基础治疗量
    "DamageType": 2,
    "TargetBuffIds": [],
    "SelfBuffIds": [],
    "SkillParams": [8000]  // 80% 魔法攻击力加成
}
```

### 示例5：群体Buff技能
```json
{
    "Id": 10005,
    "Name": "战斗怒吼",
    "Desc": "提升自己的攻击力并为队友增加护甲",
    "SkillType": "NormalDamage",
    "BaseDamage": 0,  // 无伤害
    "DamageType": 1,
    "TargetBuffIds": [2002],  // 给队友的护甲 Buff
    "SelfBuffIds": [2001],    // 给自己的攻击力 Buff
    "SkillParams": []
}
```

## 如何添加新的技能类型

### 步骤1：创建 Behavior 类
在 `Assets/GameLogic/Skill/Behaviors/` 目录下创建新的 Behavior：

```csharp
using UnityEngine;

namespace GameLogic.Skill.Behaviors
{
    /// <summary>
    /// 自定义技能行为
    /// </summary>
    public class MyCustomSkillBehavior : SkillBehaviorBase
    {
        public override SkillExecuteResult Execute(SkillContext context)
        {
            var result = new SkillExecuteResult { Success = true };

            // 实现你的技能逻辑
            // 可以使用以下辅助方法：
            // - _CalculateDamage(context) : 计算伤害
            // - _ApplyDamage(targetId, damage) : 应用伤害
            // - _ApplyHeal(targetId, healAmount) : 应用治疗
            // - _ApplyBuffs(targetId, buffIds, sourceId) : 应用 Buff

            return result;
        }
    }
}
```

### 步骤2：配置技能
在配置表中设置 `SkillType = "MyCustom"`（去掉 "SkillBehavior" 后缀）

### 步骤3：测试
系统会自动通过反射加载新的 Behavior，无需手动注册。

## 注意事项

1. **SkillType 命名规则**：配置表中的 `SkillType` 必须对应 `{SkillType}SkillBehavior` 类
2. **SkillParams 万分比**：所有比例类参数使用万分比（0-10000），避免浮点数精度问题
3. **Buff 数组**：`TargetBuffIds` 和 `SelfBuffIds` 支持多个 Buff 同时添加
4. **BaseDamage 复用**：治疗技能可以复用 `BaseDamage` 字段作为基础治疗量
5. **DamageType**：1=物理，2=魔法（影响使用哪个防御属性）
