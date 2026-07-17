# -*- coding: utf-8 -*-
"""每天吃一个 Prolactin，30 天模拟（现行模型，2026-07）。

  - 每日：先按 SeverityPerDay=0.10 衰减，再吃药 ΔL=0.5
  - 耐受仅记录，不乘进水
"""
from __future__ import print_function

SEVERITY_PER_DAY = 0.10
RAW = 0.5
DOSE_TO_L = 1.0
TOL_PER_DOSE = 0.044
TOL_PER_DAY = -0.015
L_EPSILON = 1e-5
DAYS = 30


def main():
    t, L = 0.0, 0.0
    total_in = 0.0
    print(u"=== 每日 1 剂 Prolactin，持续 %d 天（现行 SeverityPerDay）===" % DAYS)
    for day in range(DAYS):
        t = max(0.0, t + TOL_PER_DAY)
        L = max(0.0, L - SEVERITY_PER_DAY)
        if L < L_EPSILON:
            L = 0.0
        L += RAW * DOSE_TO_L
        total_in += RAW * DOSE_TO_L
        t = min(1.0, t + TOL_PER_DOSE)
    remain = L / SEVERITY_PER_DAY if L > L_EPSILON else 0.0
    print(u"游戏内经过时间：%d 天" % DAYS)
    print(u"%d 日末 耐受 t：%.4f" % (DAYS, t))
    print(u"%d 日末 水池 L：%.4f" % (DAYS, L))
    print(u"累计进水（各次 ΔL 之和）：%.4f" % total_in)
    print(u"当前衰减：%.4f / 天" % SEVERITY_PER_DAY)
    print(u"剩余天数（L/%.2f）：%.2f 天" % (SEVERITY_PER_DAY, remain))
    print("")
    print(u"说明：进水 = 30×0.5；每日先衰减再吃药。停药后约 remain 天 L→0。")


if __name__ == "__main__":
    main()
