// rjw7：拘束类型迁入 rjw.Modules.Bondage；Ed86 master / 1.6 仍在 rjw 根命名空间。
#if RJW_BONDAGE_IN_MODULES
global using bondage_gear_def = rjw.Modules.Bondage.bondage_gear_def;
global using bondage_gear = rjw.Modules.Bondage.bondage_gear;
global using bondage_gear_soul = rjw.Modules.Bondage.bondage_gear_soul;
global using CompUnlockBondageGear = rjw.Modules.Bondage.CompUnlockBondageGear;
global using CompHoloCryptoStamped = rjw.Modules.Bondage.CompHoloCryptoStamped;
global using static rjw.Modules.Bondage.bondage_gear_extensions;
#endif