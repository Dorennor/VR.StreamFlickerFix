#!/usr/bin/env bash
# The runs behind the report's extra tables, ~6 s each. usage: matrix.sh buffers|monitors
cd "$(dirname "$0")"
run() { echo "== $1"; bash run.sh "$2" "$3" | grep -v "^format"; }
case "$1" in
  buffers) for b in 2 3 4 5; do run "$b buffers" "4 240 0 $b 0" "dda 2 2 0 0 $b"; done ;;
  monitors) for m in 0 1; do for a in wgc dda; do run "monitor $m, $a" "4 240 0 3 $m" "$a 2 2 0 $m"; done; done ;;
  *) echo "usage: matrix.sh buffers|monitors"; exit 1 ;;
esac
