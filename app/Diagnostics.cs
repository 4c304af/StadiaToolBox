// StadiaToolBox - SPDX-License-Identifier: GPL-3.0
// Copyright (C) 2026 StadiaToolBox contributors
// Portions based on minysito/StadiaLink (GPL-3.0).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

// Wired report-rate diagnostics: reads the HID input report stream of the
// connected controller and measures how often new reports actually arrive.
// This is the only trustworthy way to see whether a 1000 Hz firmware patch
// took effect, because the feature report query path is polled by this app.
namespace StadiaStudio {
    public sealed class RateProbe : IDisposable {
        readonly RawHid hid;
        readonly List<long> stamps = new List<long>(8192);
        Thread worker;
        volatile bool running;
        volatile bool cancelled;

        public string Path { get; private set; }
        public double Hertz { get; private set; }
        public double MedianMs { get; private set; }
        public double MinMs { get; private set; }
        public double MaxMs { get; private set; }
        public int Samples { get { return stamps.Count; } }
        public int Dropped { get; private set; }

        public RateProbe(string path) {
            Path = path;
            hid = new RawHid(path);
        }

        public void Start(int milliseconds) {
            if (running) return;
            running = true;
            cancelled = false;
            stamps.Clear();
            worker = new Thread(() => Run(milliseconds));
            worker.IsBackground = true;
            worker.Start();
        }

        public bool Running { get { return running; } }

        public void Cancel() { cancelled = true; }

        void Run(int milliseconds) {
            Stopwatch clock = Stopwatch.StartNew();
            try {
                while (running && !cancelled && clock.ElapsedMilliseconds < milliseconds) {
                    byte[] report = null;
                    // RawHid.ReadReport throws on timeout; a timeout just means the
                    // controller had nothing new to send in that slice.
                    try { report = hid.ReadReport(50); }
                    catch { if (!running || cancelled) break; continue; }
                    if (report == null) continue;
                    stamps.Add(clock.ElapsedTicks);
                }
            } catch {
                // Keep whatever was measured before the link failed.
            } finally {
                running = false;
                Compute(clock);
            }
        }

        void Compute(Stopwatch clock) {
            if (stamps.Count < 2) {
                Hertz = 0;
                MedianMs = 0;
                MinMs = 0;
                MaxMs = 0;
                return;
            }
            double seconds = (stamps[stamps.Count - 1] - stamps[0]) / (double)Stopwatch.Frequency;
            Hertz = seconds > 0 ? (stamps.Count - 1) / seconds : 0;

            List<double> gaps = new List<double>(stamps.Count - 1);
            int dropped = 0;
            for (int i = 1; i < stamps.Count; i++) {
                double ms = (stamps[i] - stamps[i - 1]) * 1000.0 / Stopwatch.Frequency;
                gaps.Add(ms);
                // Gap far beyond the expected cadence means the host lost a report.
                if (ms > 4.0) dropped++;
            }
            gaps.Sort();
            MedianMs = gaps[gaps.Count / 2];
            MinMs = gaps[0];
            MaxMs = gaps[gaps.Count - 1];
            Dropped = dropped;
        }

        public void Dispose() {
            running = false;
            cancelled = true;
            Thread w = worker;
            if (w != null && w.IsAlive) w.Join(500);
            worker = null;
            try { hid.Dispose(); } catch { }
        }
    }
}
