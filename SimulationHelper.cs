using System;
using System.Collections.Generic;
using System.Linq;

namespace DiagramDesigner
{
    public static class SimulationHelper
    {

        public static double RunMultiHopSimulation(
        int customerCount,
        double arrivalRate,
        double avgPacketSize,
        double[] serviceRates)
        {
            int N = customerCount;
            int hopNum = serviceRates.Length;

            var rng = new Random(42);

            // 每个包长度 l[i]
            double[] l = new double[N];
            for (int i = 0; i < N; i++)
            {
                l[i] = Exponential(rng, 1.0) * avgPacketSize;
            }

            // 到达间隔 t[i]
            double[] t = new double[N - 1];
            for (int i = 0; i < N - 1; i++)
            {
                t[i] = Exponential(rng, arrivalRate);
            }

            // 到达时刻 a[i]
            double[] a = new double[N];
            a[0] = 0;
            for (int i = 1; i < N; i++)
            {
                a[i] = a[i - 1] + t[i - 1];
            }

            // 初始时刻为 a
            double[] currentArrival = a;

            double[][] wq = new double[hopNum][];
            double[][] s = new double[hopNum][];
            double[][] e = new double[hopNum][];

            for (int h = 0; h < hopNum; h++)
            {
                wq[h] = new double[N];
                s[h] = new double[N];
                e[h] = new double[N];

                double c = serviceRates[h];
                for (int i = 0; i < N; i++)
                {
                    s[h][i] = l[i] / c;
                }

                // 等待时间 wq
                wq[h][0] = 0.0;
                for (int i = 1; i < N; i++)
                {
                    double interArrival = currentArrival[i] - currentArrival[i - 1];
                    wq[h][i] = Math.Max(0.0, wq[h][i - 1] + s[h][i - 1] - interArrival);
                }

                // 离开时间
                for (int i = 0; i < N; i++)
                {
                    e[h][i] = currentArrival[i] + wq[h][i] + s[h][i];
                }

                // 准备下一跳的到达时间
                if (h < hopNum - 1)
                {
                    currentArrival = e[h];
                }
            }

            // 统计总时延
            double totalDelaySum = 0.0;
            for (int i = 0; i < N; i++)
            {
                double sum = 0.0;
                for (int h = 0; h < hopNum; h++)
                {
                    sum += wq[h][i] + s[h][i];
                }
                totalDelaySum += sum;
            }

            double meanDelay = totalDelaySum / N;
            return meanDelay ; // 转成毫秒
        }

        private static double Exponential(Random rng, double rate)
        {
            double u = rng.NextDouble();
            return -Math.Log(u) / rate;
        }


    }
}
