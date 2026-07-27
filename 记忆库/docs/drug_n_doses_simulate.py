# -*- coding: utf-8 -*-
"""吃药 n 次、不同时间 —— L 与剩余天数模拟（现行模型，2026-07）。

现行：
  - 吸收延迟 0.25 天（BaseAbsorptionDelayTicks=15000）
  - 生效时 ΔL = raw × C_dose（不乘 E_tol）
  - L 按 SeverityPerDay=0.10 线性衰减（步进用小步长近似）
  - 剩余天数 ≈ L / 0.10

用法：python drug_n_doses_simulate.py
"""
from __future__ import print_function

ABSORPTION_DELAY_DAYS = 15000 / 60000.0
TICKS_PER_DAY = 60000
STEP_TICKS = 200
STEP_DAYS = STEP_TICKS / float(TICKS_PER_DAY)

TOLERANCE_PER_DOSE_PROLACTIN = 0.044
TOLERANCE_PER_DOSE_LUCILACTIN = 0.176
TOLERANCE_PER_DAY = -0.015
SEVERITY_PER_DAY = 0.10
L_EPSILON = 1e-5
DOSE_TO_L = 1.0

PROLACTIN = ("Prolactin", 0.5, TOLERANCE_PER_DOSE_PROLACTIN)
LUCILACTIN = ("Lucilactin", 2.0, TOLERANCE_PER_DOSE_LUCILACTIN)


def remaining_days(L):
    if L <= L_EPSILON:
        return 0.0
    return L / SEVERITY_PER_DAY


def step_decay(L, t):
    t_next = max(0.0, t + TOLERANCE_PER_DAY * STEP_DAYS)
    L_next = max(0.0, L - SEVERITY_PER_DAY * STEP_DAYS)
    if L_next < L_EPSILON:
        L_next = 0.0
    return t_next, L_next


def apply_dose(L, t, raw_severity, tolerance_per_dose):
    L_new = L + raw_severity * DOSE_TO_L
    t_new = min(1.0, t + tolerance_per_dose)
    return t_new, L_new


def simulate(dose_times, drug_preset, absorption_delay=ABSORPTION_DELAY_DAYS, max_days=30.0, sample_interval_days=0.5):
    name, raw_severity, tolerance_per_dose = drug_preset
    apply_events = sorted(d + absorption_delay for d in dose_times)

    L, t = 0.0, 0.0
    day = 0.0
    rows = []
    ei = 0

    def sample(label):
        rows.append((day, L, t, remaining_days(L), label))

    while day < max_days + 1e-9:
        next_apply = apply_events[ei] if ei < len(apply_events) else None
        next_sample = (int(day / sample_interval_days) + 1) * sample_interval_days
        candidates = [max_days]
        if next_apply is not None:
            candidates.append(next_apply)
        candidates.append(next_sample)
        target = min(candidates)
        if target <= day + 1e-12:
            target = day + STEP_DAYS

        while day + STEP_DAYS < target - 1e-12:
            t, L = step_decay(L, t)
            day += STEP_DAYS

        # 对齐到 target
        frac = max(0.0, target - day)
        if frac > 1e-12:
            t = max(0.0, t + TOLERANCE_PER_DAY * frac)
            L = max(0.0, L - SEVERITY_PER_DAY * frac)
            if L < L_EPSILON:
                L = 0.0
            day = target

        if next_apply is not None and abs(day - next_apply) < 1e-9:
            t, L = apply_dose(L, t, raw_severity, tolerance_per_dose)
            sample(u"吸收生效")
            ei += 1
        elif abs(day - next_sample) < 1e-9 or day >= max_days - 1e-9:
            sample(u"采样")

        if day >= max_days - 1e-9:
            break

    return rows, name


def print_table(rows, name, dose_times):
    print(u"【%s】 吃药时间(日) = %s" % (name, dose_times))
    print("-" * 85)
    print(u"%10s | %8s | %8s | %16s | %s" % (u"时间(日)", u"L", u"耐受t", u"剩余有效天数(约)", u"备注"))
    print("-" * 85)
    for day, L, t, rem, label in rows:
        if label == u"吸收生效" or (day * 2) % 1 == 0 or rem < 0.5:
            print(u"%10.2f | %8.3f | %8.3f | %16.2f | %s" % (day, L, t, rem, label))
    print("-" * 85)
    print("")


def main():
    print("=" * 90)
    print(u"吃药 n 次 · 现行：吸收延迟 0.25 日；ΔL=raw；日衰减 SeverityPerDay=%.2f" % SEVERITY_PER_DAY)
    print("=" * 90)
    print("")
    scenarios = [
        ([0.0], PROLACTIN),
        ([0.0], LUCILACTIN),
        ([0.0, 0.5, 1.0], PROLACTIN),
        ([0.0, 1.0, 2.0, 3.0, 4.0], PROLACTIN),
        ([0.0, 0.25, 0.5], PROLACTIN),
        ([0.0, 2.0], LUCILACTIN),
    ]
    for times, drug in scenarios:
        rows, name = simulate(times, drug)
        print_table(rows, name, times)
    print(u"说明：剩余天数 = L / %.2f；耐受 t 不乘进水。" % SEVERITY_PER_DAY)


if __name__ == "__main__":
    main()
