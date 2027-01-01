#!/bin/sh
# Checks the rules of community.sql. Needs only Postgres on this computer.
set -e
here=$(cd "$(dirname "$0")" && pwd)
psql -q postgres -c 'drop database if exists community_test' -c 'create database community_test'
psql -v ON_ERROR_STOP=1 -q -t -A -f "$here/test.sql" community_test | grep -v '^$'
