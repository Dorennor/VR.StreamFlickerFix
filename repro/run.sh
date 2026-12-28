#!/usr/bin/env bash
# usage: run.sh "<game args>" "<capture args>" ["<cover args>"]   One test: ~5 s fullscreen window, capture, present mode trace.
cd "$(dirname "$0")/obj"
"${PRESENTMON:-/d/Documents/External Projects/PresentMon/PresentMon-2.6.0-x64.exe}" --process_name game.exe --output_file present.csv --v2_metrics --session_name StreamFlicker --timed ${SECONDS_TRACED:-5} --terminate_after_timed --no_console_stats --stop_existing_session >/dev/null 2>&1 &
sleep 0.5
./game.exe ${1:-4 120} >/dev/null & 
sleep 0.7; [ -n "$3" ] && ./cover.exe $3 &
sleep ${CAPTURE_DELAY:-1.2}; ./capture.exe $2; wait
"${PYTHON:-/d/Documents/External Projects/python-3.14.10-embed-amd64/python.exe}" -I -c "
import csv,itertools
m=[r['PresentMode'] for r in csv.DictReader(open('present.csv',encoding='utf-8-sig'))]
print('present:',' > '.join(f'{k} x{len(list(g))}' for k,g in itertools.groupby(m)))"
