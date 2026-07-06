CREATE TABLE "blockchain_data" (
	"blockchain_name"	TEXT NOT NULL,
	"created_at"	INTEGER NOT NULL,
	"json_response"	TEXT NOT NULL,
	PRIMARY KEY("blockchain_name","created_at")
);