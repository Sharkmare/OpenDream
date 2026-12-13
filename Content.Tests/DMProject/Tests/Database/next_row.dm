/proc/RunTest()
	var/database/db = new("next_row.db")

	var/database/query/query = new("SELECT 1 AS a UNION ALL SELECT 2;")
	ASSERT(query.NextRow() == 0)

	query.Execute(db)
	ASSERT(query.NextRow() == 1)
	ASSERT(query.NextRow() == 1)
	ASSERT(query.NextRow() == 0)

	query = new("CREATE TABLE foobar (id int)")
	query.Execute(db)
	ASSERT(query.NextRow() == 0)

	query = new("SELECT * FROM missing_table")
	query.Execute(db)
	ASSERT(query.NextRow() == 0)

	del(query)
	del(db)

	fdel("next_row.db")
