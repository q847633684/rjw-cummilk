# -*- coding: utf-8 -*-
"""耐受 + 水池 L 模拟（现行模型，2026-07）。

现行（对齐代码 / LactatingPatch / ADR-001）：
  - 进水：ΔL = raw × C_dose（本 mod 不乘 E_tol；耐受只影响成瘾条展示）
  - L 衰减：SeverityPerDay = -0.10 → 每日固定减 0.10（与 Severity 同步）
  - 剩余天数 ≈ L / 0.10
  - 吸收延迟未建模（本脚本按「日」粒度，吃药当日生效）

用法：python tolerance_pool_simulate.py
"""
from __future__ import print_function

TOLERANCE_PER_DOSE_PROLACTIN = 0.044
TOLERANCE_PER_DOSE_LUCILACTIN = 0.176
TOLERANCE_PER_DAY = -0.015  # 耐受 hediff 自然消退（信息用，不乘进水）
SEVERITY_PER_DAY = 0.10     # Patches/LactatingPatch.xml |severityPerDay|
L_EPSILON = 1e-5
DOSE_TO_L = 1.0

RAW_PROLACTIN = 0.5
RAW_LUCILACTIN = 2.0


def remaining_days(L):
    if L <= L_EPSILON:
        return 0.0
    return L / SEVERITY_PER_DAY


def run_day_decay_only(t, L):
    t = max(0.0, t + TOLERANCE_PER_DAY)
    L = max(0.0, L - SEVERITY_PER_DAY)
    if L < L_EPSILON:
        L = 0.0
    return t, L


def run_day(t, L, doses_prolactin=0, doses_lucilactin=0):
    t, L = run_day_decay_only(t, L)
    for _ in range(doses_prolactin):
        L += RAW_PROLACTIN * DOSE_TO_L
        t = min(1.0, t + TOLERANCE_PER_DOSE_PROLACTIN)
    for _ in range(doses_lucilactin):
        L += RAW_LUCILACTIN * DOSE_TO_L
        t = min(1.0, t + TOLERANCE_PER_DOSE_LUCILACTIN)
    if L < L_EPSILON:
        L = 0.0
    return t, L


def simulate_one_shot(name, raw, tol_per_dose, max_days=40):
    t, L = 0.0, 0.0
    L += raw * DOSE_TO_L
    t = min(1.0, t + tol_per_dose)
    print(u"【%s】一剂" % name)
    print(u"  初始 L = %.3f，耐受 t = %.3f" % (L, t))
    print(u"  预计剩余约 %.1f 天（L/%.2f）" % (remaining_days(L), SEVERITY_PER_DAY))
    print(u"  前几日 L 变化：")
    print(u"    日 0 末  t=%.3f  L=%.3f" % (t, L))
    for day in range(1, max_days + 1):
        t, L = run_day_decay_only(t, L)
        print(u"    日 %d 末  t=%.3f  L=%.3f" % (day, t, L))
        if L <= L_EPSILON:
            print(u"  约 %d 天后 L→0" % day)
            break
    print("")


def main():
    print("=" * 70)
    print(u"只打一针模拟：现行 ΔL=raw×C_dose；日衰减 SeverityPerDay=%.2f" % SEVERITY_PER_DAY)
    print("=" * 70)
    print("")
    simulate_one_shot(u"Prolactin (0.5)", RAW_PROLACTIN, TOLERANCE_PER_DOSE_PROLACTIN)
    simulate_one_shot(u"Lucilactin (2.0)", RAW_LUCILACTIN, TOLERANCE_PER_DOSE_LUCILACTIN)
    print("=" * 70)
    print(u"说明：耐受 t 仍随吃药上升，但不再乘进水；剩余天数 = L / %.2f" % SEVERITY_PER_DAY)
    print("=" * 70)


if __name__ == "__main__":
    main()
