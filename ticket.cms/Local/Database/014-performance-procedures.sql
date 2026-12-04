USE ticket_local;
DELIMITER $$
DROP FUNCTION IF EXISTS LocalP2SkuSlug$$
CREATE FUNCTION LocalP2SkuSlug(label VARCHAR(50)) RETURNS VARCHAR(100) DETERMINISTIC NO SQL
BEGIN
 SET label=REPLACE(REPLACE(label,'đ','d'),'Đ','D');
 SET label=REPLACE(label,CONVERT(0xc380 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc381 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc382 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc383 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc384 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc385 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc387 USING utf8mb4),'C');
 SET label=REPLACE(label,CONVERT(0xc388 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xc389 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xc38a USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xc38b USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xc38c USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xc38d USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xc38e USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xc38f USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xc391 USING utf8mb4),'N');
 SET label=REPLACE(label,CONVERT(0xc392 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc393 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc394 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc395 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc396 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc399 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc39a USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc39b USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc39c USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc39d USING utf8mb4),'Y');
 SET label=REPLACE(label,CONVERT(0xc3a0 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc3a1 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc3a2 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc3a3 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc3a4 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc3a5 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc3a7 USING utf8mb4),'c');
 SET label=REPLACE(label,CONVERT(0xc3a8 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xc3a9 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xc3aa USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xc3ab USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xc3ac USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xc3ad USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xc3ae USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xc3af USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xc3b1 USING utf8mb4),'n');
 SET label=REPLACE(label,CONVERT(0xc3b2 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc3b3 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc3b4 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc3b5 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc3b6 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc3b9 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc3ba USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc3bb USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc3bc USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc3bd USING utf8mb4),'y');
 SET label=REPLACE(label,CONVERT(0xc3bf USING utf8mb4),'y');
 SET label=REPLACE(label,CONVERT(0xc480 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc481 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc482 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc483 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc484 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc485 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc486 USING utf8mb4),'C');
 SET label=REPLACE(label,CONVERT(0xc487 USING utf8mb4),'c');
 SET label=REPLACE(label,CONVERT(0xc488 USING utf8mb4),'C');
 SET label=REPLACE(label,CONVERT(0xc489 USING utf8mb4),'c');
 SET label=REPLACE(label,CONVERT(0xc48a USING utf8mb4),'C');
 SET label=REPLACE(label,CONVERT(0xc48b USING utf8mb4),'c');
 SET label=REPLACE(label,CONVERT(0xc48c USING utf8mb4),'C');
 SET label=REPLACE(label,CONVERT(0xc48d USING utf8mb4),'c');
 SET label=REPLACE(label,CONVERT(0xc48e USING utf8mb4),'D');
 SET label=REPLACE(label,CONVERT(0xc48f USING utf8mb4),'d');
 SET label=REPLACE(label,CONVERT(0xc492 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xc493 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xc494 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xc495 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xc496 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xc497 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xc498 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xc499 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xc49a USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xc49b USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xc49c USING utf8mb4),'G');
 SET label=REPLACE(label,CONVERT(0xc49d USING utf8mb4),'g');
 SET label=REPLACE(label,CONVERT(0xc49e USING utf8mb4),'G');
 SET label=REPLACE(label,CONVERT(0xc49f USING utf8mb4),'g');
 SET label=REPLACE(label,CONVERT(0xc4a0 USING utf8mb4),'G');
 SET label=REPLACE(label,CONVERT(0xc4a1 USING utf8mb4),'g');
 SET label=REPLACE(label,CONVERT(0xc4a2 USING utf8mb4),'G');
 SET label=REPLACE(label,CONVERT(0xc4a3 USING utf8mb4),'g');
 SET label=REPLACE(label,CONVERT(0xc4a4 USING utf8mb4),'H');
 SET label=REPLACE(label,CONVERT(0xc4a5 USING utf8mb4),'h');
 SET label=REPLACE(label,CONVERT(0xc4a8 USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xc4a9 USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xc4aa USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xc4ab USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xc4ac USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xc4ad USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xc4ae USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xc4af USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xc4b0 USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xc4b4 USING utf8mb4),'J');
 SET label=REPLACE(label,CONVERT(0xc4b5 USING utf8mb4),'j');
 SET label=REPLACE(label,CONVERT(0xc4b6 USING utf8mb4),'K');
 SET label=REPLACE(label,CONVERT(0xc4b7 USING utf8mb4),'k');
 SET label=REPLACE(label,CONVERT(0xc4b9 USING utf8mb4),'L');
 SET label=REPLACE(label,CONVERT(0xc4ba USING utf8mb4),'l');
 SET label=REPLACE(label,CONVERT(0xc4bb USING utf8mb4),'L');
 SET label=REPLACE(label,CONVERT(0xc4bc USING utf8mb4),'l');
 SET label=REPLACE(label,CONVERT(0xc4bd USING utf8mb4),'L');
 SET label=REPLACE(label,CONVERT(0xc4be USING utf8mb4),'l');
 SET label=REPLACE(label,CONVERT(0xc583 USING utf8mb4),'N');
 SET label=REPLACE(label,CONVERT(0xc584 USING utf8mb4),'n');
 SET label=REPLACE(label,CONVERT(0xc585 USING utf8mb4),'N');
 SET label=REPLACE(label,CONVERT(0xc586 USING utf8mb4),'n');
 SET label=REPLACE(label,CONVERT(0xc587 USING utf8mb4),'N');
 SET label=REPLACE(label,CONVERT(0xc588 USING utf8mb4),'n');
 SET label=REPLACE(label,CONVERT(0xc58c USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc58d USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc58e USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc58f USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc590 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc591 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc594 USING utf8mb4),'R');
 SET label=REPLACE(label,CONVERT(0xc595 USING utf8mb4),'r');
 SET label=REPLACE(label,CONVERT(0xc596 USING utf8mb4),'R');
 SET label=REPLACE(label,CONVERT(0xc597 USING utf8mb4),'r');
 SET label=REPLACE(label,CONVERT(0xc598 USING utf8mb4),'R');
 SET label=REPLACE(label,CONVERT(0xc599 USING utf8mb4),'r');
 SET label=REPLACE(label,CONVERT(0xc59a USING utf8mb4),'S');
 SET label=REPLACE(label,CONVERT(0xc59b USING utf8mb4),'s');
 SET label=REPLACE(label,CONVERT(0xc59c USING utf8mb4),'S');
 SET label=REPLACE(label,CONVERT(0xc59d USING utf8mb4),'s');
 SET label=REPLACE(label,CONVERT(0xc59e USING utf8mb4),'S');
 SET label=REPLACE(label,CONVERT(0xc59f USING utf8mb4),'s');
 SET label=REPLACE(label,CONVERT(0xc5a0 USING utf8mb4),'S');
 SET label=REPLACE(label,CONVERT(0xc5a1 USING utf8mb4),'s');
 SET label=REPLACE(label,CONVERT(0xc5a2 USING utf8mb4),'T');
 SET label=REPLACE(label,CONVERT(0xc5a3 USING utf8mb4),'t');
 SET label=REPLACE(label,CONVERT(0xc5a4 USING utf8mb4),'T');
 SET label=REPLACE(label,CONVERT(0xc5a5 USING utf8mb4),'t');
 SET label=REPLACE(label,CONVERT(0xc5a8 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc5a9 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc5aa USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc5ab USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc5ac USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc5ad USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc5ae USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc5af USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc5b0 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc5b1 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc5b2 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc5b3 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc5b4 USING utf8mb4),'W');
 SET label=REPLACE(label,CONVERT(0xc5b5 USING utf8mb4),'w');
 SET label=REPLACE(label,CONVERT(0xc5b6 USING utf8mb4),'Y');
 SET label=REPLACE(label,CONVERT(0xc5b7 USING utf8mb4),'y');
 SET label=REPLACE(label,CONVERT(0xc5b8 USING utf8mb4),'Y');
 SET label=REPLACE(label,CONVERT(0xc5b9 USING utf8mb4),'Z');
 SET label=REPLACE(label,CONVERT(0xc5ba USING utf8mb4),'z');
 SET label=REPLACE(label,CONVERT(0xc5bb USING utf8mb4),'Z');
 SET label=REPLACE(label,CONVERT(0xc5bc USING utf8mb4),'z');
 SET label=REPLACE(label,CONVERT(0xc5bd USING utf8mb4),'Z');
 SET label=REPLACE(label,CONVERT(0xc5be USING utf8mb4),'z');
 SET label=REPLACE(label,CONVERT(0xc6a0 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc6a1 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc6af USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc6b0 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc78d USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc78e USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc78f USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xc790 USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xc791 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc792 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc793 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc794 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc795 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc796 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc797 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc798 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc799 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc79a USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc79b USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc79c USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc79e USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc79f USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc7a0 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc7a1 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc7a6 USING utf8mb4),'G');
 SET label=REPLACE(label,CONVERT(0xc7a7 USING utf8mb4),'g');
 SET label=REPLACE(label,CONVERT(0xc7a8 USING utf8mb4),'K');
 SET label=REPLACE(label,CONVERT(0xc7a9 USING utf8mb4),'k');
 SET label=REPLACE(label,CONVERT(0xc7aa USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc7ab USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc7ac USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc7ad USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc7b0 USING utf8mb4),'j');
 SET label=REPLACE(label,CONVERT(0xc7b4 USING utf8mb4),'G');
 SET label=REPLACE(label,CONVERT(0xc7b5 USING utf8mb4),'g');
 SET label=REPLACE(label,CONVERT(0xc7b8 USING utf8mb4),'N');
 SET label=REPLACE(label,CONVERT(0xc7b9 USING utf8mb4),'n');
 SET label=REPLACE(label,CONVERT(0xc7ba USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc7bb USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc880 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc881 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc882 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc883 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc884 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xc885 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xc886 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xc887 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xc888 USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xc889 USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xc88a USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xc88b USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xc88c USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc88d USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc88e USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc88f USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc890 USING utf8mb4),'R');
 SET label=REPLACE(label,CONVERT(0xc891 USING utf8mb4),'r');
 SET label=REPLACE(label,CONVERT(0xc892 USING utf8mb4),'R');
 SET label=REPLACE(label,CONVERT(0xc893 USING utf8mb4),'r');
 SET label=REPLACE(label,CONVERT(0xc894 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc895 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc896 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xc897 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xc898 USING utf8mb4),'S');
 SET label=REPLACE(label,CONVERT(0xc899 USING utf8mb4),'s');
 SET label=REPLACE(label,CONVERT(0xc89a USING utf8mb4),'T');
 SET label=REPLACE(label,CONVERT(0xc89b USING utf8mb4),'t');
 SET label=REPLACE(label,CONVERT(0xc89e USING utf8mb4),'H');
 SET label=REPLACE(label,CONVERT(0xc89f USING utf8mb4),'h');
 SET label=REPLACE(label,CONVERT(0xc8a6 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xc8a7 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xc8a8 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xc8a9 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xc8aa USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc8ab USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc8ac USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc8ad USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc8ae USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc8af USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc8b0 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xc8b1 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xc8b2 USING utf8mb4),'Y');
 SET label=REPLACE(label,CONVERT(0xc8b3 USING utf8mb4),'y');
 SET label=REPLACE(label,CONVERT(0xe1b880 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xe1b881 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xe1b882 USING utf8mb4),'B');
 SET label=REPLACE(label,CONVERT(0xe1b883 USING utf8mb4),'b');
 SET label=REPLACE(label,CONVERT(0xe1b884 USING utf8mb4),'B');
 SET label=REPLACE(label,CONVERT(0xe1b885 USING utf8mb4),'b');
 SET label=REPLACE(label,CONVERT(0xe1b886 USING utf8mb4),'B');
 SET label=REPLACE(label,CONVERT(0xe1b887 USING utf8mb4),'b');
 SET label=REPLACE(label,CONVERT(0xe1b888 USING utf8mb4),'C');
 SET label=REPLACE(label,CONVERT(0xe1b889 USING utf8mb4),'c');
 SET label=REPLACE(label,CONVERT(0xe1b88a USING utf8mb4),'D');
 SET label=REPLACE(label,CONVERT(0xe1b88b USING utf8mb4),'d');
 SET label=REPLACE(label,CONVERT(0xe1b88c USING utf8mb4),'D');
 SET label=REPLACE(label,CONVERT(0xe1b88d USING utf8mb4),'d');
 SET label=REPLACE(label,CONVERT(0xe1b88e USING utf8mb4),'D');
 SET label=REPLACE(label,CONVERT(0xe1b88f USING utf8mb4),'d');
 SET label=REPLACE(label,CONVERT(0xe1b890 USING utf8mb4),'D');
 SET label=REPLACE(label,CONVERT(0xe1b891 USING utf8mb4),'d');
 SET label=REPLACE(label,CONVERT(0xe1b892 USING utf8mb4),'D');
 SET label=REPLACE(label,CONVERT(0xe1b893 USING utf8mb4),'d');
 SET label=REPLACE(label,CONVERT(0xe1b894 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xe1b895 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xe1b896 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xe1b897 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xe1b898 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xe1b899 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xe1b89a USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xe1b89b USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xe1b89c USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xe1b89d USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xe1b89e USING utf8mb4),'F');
 SET label=REPLACE(label,CONVERT(0xe1b89f USING utf8mb4),'f');
 SET label=REPLACE(label,CONVERT(0xe1b8a0 USING utf8mb4),'G');
 SET label=REPLACE(label,CONVERT(0xe1b8a1 USING utf8mb4),'g');
 SET label=REPLACE(label,CONVERT(0xe1b8a2 USING utf8mb4),'H');
 SET label=REPLACE(label,CONVERT(0xe1b8a3 USING utf8mb4),'h');
 SET label=REPLACE(label,CONVERT(0xe1b8a4 USING utf8mb4),'H');
 SET label=REPLACE(label,CONVERT(0xe1b8a5 USING utf8mb4),'h');
 SET label=REPLACE(label,CONVERT(0xe1b8a6 USING utf8mb4),'H');
 SET label=REPLACE(label,CONVERT(0xe1b8a7 USING utf8mb4),'h');
 SET label=REPLACE(label,CONVERT(0xe1b8a8 USING utf8mb4),'H');
 SET label=REPLACE(label,CONVERT(0xe1b8a9 USING utf8mb4),'h');
 SET label=REPLACE(label,CONVERT(0xe1b8aa USING utf8mb4),'H');
 SET label=REPLACE(label,CONVERT(0xe1b8ab USING utf8mb4),'h');
 SET label=REPLACE(label,CONVERT(0xe1b8ac USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xe1b8ad USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xe1b8ae USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xe1b8af USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xe1b8b0 USING utf8mb4),'K');
 SET label=REPLACE(label,CONVERT(0xe1b8b1 USING utf8mb4),'k');
 SET label=REPLACE(label,CONVERT(0xe1b8b2 USING utf8mb4),'K');
 SET label=REPLACE(label,CONVERT(0xe1b8b3 USING utf8mb4),'k');
 SET label=REPLACE(label,CONVERT(0xe1b8b4 USING utf8mb4),'K');
 SET label=REPLACE(label,CONVERT(0xe1b8b5 USING utf8mb4),'k');
 SET label=REPLACE(label,CONVERT(0xe1b8b6 USING utf8mb4),'L');
 SET label=REPLACE(label,CONVERT(0xe1b8b7 USING utf8mb4),'l');
 SET label=REPLACE(label,CONVERT(0xe1b8b8 USING utf8mb4),'L');
 SET label=REPLACE(label,CONVERT(0xe1b8b9 USING utf8mb4),'l');
 SET label=REPLACE(label,CONVERT(0xe1b8ba USING utf8mb4),'L');
 SET label=REPLACE(label,CONVERT(0xe1b8bb USING utf8mb4),'l');
 SET label=REPLACE(label,CONVERT(0xe1b8bc USING utf8mb4),'L');
 SET label=REPLACE(label,CONVERT(0xe1b8bd USING utf8mb4),'l');
 SET label=REPLACE(label,CONVERT(0xe1b8be USING utf8mb4),'M');
 SET label=REPLACE(label,CONVERT(0xe1b8bf USING utf8mb4),'m');
 SET label=REPLACE(label,CONVERT(0xe1b980 USING utf8mb4),'M');
 SET label=REPLACE(label,CONVERT(0xe1b981 USING utf8mb4),'m');
 SET label=REPLACE(label,CONVERT(0xe1b982 USING utf8mb4),'M');
 SET label=REPLACE(label,CONVERT(0xe1b983 USING utf8mb4),'m');
 SET label=REPLACE(label,CONVERT(0xe1b984 USING utf8mb4),'N');
 SET label=REPLACE(label,CONVERT(0xe1b985 USING utf8mb4),'n');
 SET label=REPLACE(label,CONVERT(0xe1b986 USING utf8mb4),'N');
 SET label=REPLACE(label,CONVERT(0xe1b987 USING utf8mb4),'n');
 SET label=REPLACE(label,CONVERT(0xe1b988 USING utf8mb4),'N');
 SET label=REPLACE(label,CONVERT(0xe1b989 USING utf8mb4),'n');
 SET label=REPLACE(label,CONVERT(0xe1b98a USING utf8mb4),'N');
 SET label=REPLACE(label,CONVERT(0xe1b98b USING utf8mb4),'n');
 SET label=REPLACE(label,CONVERT(0xe1b98c USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1b98d USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1b98e USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1b98f USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1b990 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1b991 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1b992 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1b993 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1b994 USING utf8mb4),'P');
 SET label=REPLACE(label,CONVERT(0xe1b995 USING utf8mb4),'p');
 SET label=REPLACE(label,CONVERT(0xe1b996 USING utf8mb4),'P');
 SET label=REPLACE(label,CONVERT(0xe1b997 USING utf8mb4),'p');
 SET label=REPLACE(label,CONVERT(0xe1b998 USING utf8mb4),'R');
 SET label=REPLACE(label,CONVERT(0xe1b999 USING utf8mb4),'r');
 SET label=REPLACE(label,CONVERT(0xe1b99a USING utf8mb4),'R');
 SET label=REPLACE(label,CONVERT(0xe1b99b USING utf8mb4),'r');
 SET label=REPLACE(label,CONVERT(0xe1b99c USING utf8mb4),'R');
 SET label=REPLACE(label,CONVERT(0xe1b99d USING utf8mb4),'r');
 SET label=REPLACE(label,CONVERT(0xe1b99e USING utf8mb4),'R');
 SET label=REPLACE(label,CONVERT(0xe1b99f USING utf8mb4),'r');
 SET label=REPLACE(label,CONVERT(0xe1b9a0 USING utf8mb4),'S');
 SET label=REPLACE(label,CONVERT(0xe1b9a1 USING utf8mb4),'s');
 SET label=REPLACE(label,CONVERT(0xe1b9a2 USING utf8mb4),'S');
 SET label=REPLACE(label,CONVERT(0xe1b9a3 USING utf8mb4),'s');
 SET label=REPLACE(label,CONVERT(0xe1b9a4 USING utf8mb4),'S');
 SET label=REPLACE(label,CONVERT(0xe1b9a5 USING utf8mb4),'s');
 SET label=REPLACE(label,CONVERT(0xe1b9a6 USING utf8mb4),'S');
 SET label=REPLACE(label,CONVERT(0xe1b9a7 USING utf8mb4),'s');
 SET label=REPLACE(label,CONVERT(0xe1b9a8 USING utf8mb4),'S');
 SET label=REPLACE(label,CONVERT(0xe1b9a9 USING utf8mb4),'s');
 SET label=REPLACE(label,CONVERT(0xe1b9aa USING utf8mb4),'T');
 SET label=REPLACE(label,CONVERT(0xe1b9ab USING utf8mb4),'t');
 SET label=REPLACE(label,CONVERT(0xe1b9ac USING utf8mb4),'T');
 SET label=REPLACE(label,CONVERT(0xe1b9ad USING utf8mb4),'t');
 SET label=REPLACE(label,CONVERT(0xe1b9ae USING utf8mb4),'T');
 SET label=REPLACE(label,CONVERT(0xe1b9af USING utf8mb4),'t');
 SET label=REPLACE(label,CONVERT(0xe1b9b0 USING utf8mb4),'T');
 SET label=REPLACE(label,CONVERT(0xe1b9b1 USING utf8mb4),'t');
 SET label=REPLACE(label,CONVERT(0xe1b9b2 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xe1b9b3 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xe1b9b4 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xe1b9b5 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xe1b9b6 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xe1b9b7 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xe1b9b8 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xe1b9b9 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xe1b9ba USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xe1b9bb USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xe1b9bc USING utf8mb4),'V');
 SET label=REPLACE(label,CONVERT(0xe1b9bd USING utf8mb4),'v');
 SET label=REPLACE(label,CONVERT(0xe1b9be USING utf8mb4),'V');
 SET label=REPLACE(label,CONVERT(0xe1b9bf USING utf8mb4),'v');
 SET label=REPLACE(label,CONVERT(0xe1ba80 USING utf8mb4),'W');
 SET label=REPLACE(label,CONVERT(0xe1ba81 USING utf8mb4),'w');
 SET label=REPLACE(label,CONVERT(0xe1ba82 USING utf8mb4),'W');
 SET label=REPLACE(label,CONVERT(0xe1ba83 USING utf8mb4),'w');
 SET label=REPLACE(label,CONVERT(0xe1ba84 USING utf8mb4),'W');
 SET label=REPLACE(label,CONVERT(0xe1ba85 USING utf8mb4),'w');
 SET label=REPLACE(label,CONVERT(0xe1ba86 USING utf8mb4),'W');
 SET label=REPLACE(label,CONVERT(0xe1ba87 USING utf8mb4),'w');
 SET label=REPLACE(label,CONVERT(0xe1ba88 USING utf8mb4),'W');
 SET label=REPLACE(label,CONVERT(0xe1ba89 USING utf8mb4),'w');
 SET label=REPLACE(label,CONVERT(0xe1ba8a USING utf8mb4),'X');
 SET label=REPLACE(label,CONVERT(0xe1ba8b USING utf8mb4),'x');
 SET label=REPLACE(label,CONVERT(0xe1ba8c USING utf8mb4),'X');
 SET label=REPLACE(label,CONVERT(0xe1ba8d USING utf8mb4),'x');
 SET label=REPLACE(label,CONVERT(0xe1ba8e USING utf8mb4),'Y');
 SET label=REPLACE(label,CONVERT(0xe1ba8f USING utf8mb4),'y');
 SET label=REPLACE(label,CONVERT(0xe1ba90 USING utf8mb4),'Z');
 SET label=REPLACE(label,CONVERT(0xe1ba91 USING utf8mb4),'z');
 SET label=REPLACE(label,CONVERT(0xe1ba92 USING utf8mb4),'Z');
 SET label=REPLACE(label,CONVERT(0xe1ba93 USING utf8mb4),'z');
 SET label=REPLACE(label,CONVERT(0xe1ba94 USING utf8mb4),'Z');
 SET label=REPLACE(label,CONVERT(0xe1ba95 USING utf8mb4),'z');
 SET label=REPLACE(label,CONVERT(0xe1ba96 USING utf8mb4),'h');
 SET label=REPLACE(label,CONVERT(0xe1ba97 USING utf8mb4),'t');
 SET label=REPLACE(label,CONVERT(0xe1ba98 USING utf8mb4),'w');
 SET label=REPLACE(label,CONVERT(0xe1ba99 USING utf8mb4),'y');
 SET label=REPLACE(label,CONVERT(0xe1baa0 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xe1baa1 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xe1baa2 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xe1baa3 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xe1baa4 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xe1baa5 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xe1baa6 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xe1baa7 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xe1baa8 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xe1baa9 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xe1baaa USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xe1baab USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xe1baac USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xe1baad USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xe1baae USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xe1baaf USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xe1bab0 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xe1bab1 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xe1bab2 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xe1bab3 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xe1bab4 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xe1bab5 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xe1bab6 USING utf8mb4),'A');
 SET label=REPLACE(label,CONVERT(0xe1bab7 USING utf8mb4),'a');
 SET label=REPLACE(label,CONVERT(0xe1bab8 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xe1bab9 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xe1baba USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xe1babb USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xe1babc USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xe1babd USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xe1babe USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xe1babf USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xe1bb80 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xe1bb81 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xe1bb82 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xe1bb83 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xe1bb84 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xe1bb85 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xe1bb86 USING utf8mb4),'E');
 SET label=REPLACE(label,CONVERT(0xe1bb87 USING utf8mb4),'e');
 SET label=REPLACE(label,CONVERT(0xe1bb88 USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xe1bb89 USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xe1bb8a USING utf8mb4),'I');
 SET label=REPLACE(label,CONVERT(0xe1bb8b USING utf8mb4),'i');
 SET label=REPLACE(label,CONVERT(0xe1bb8c USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1bb8d USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1bb8e USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1bb8f USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1bb90 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1bb91 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1bb92 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1bb93 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1bb94 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1bb95 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1bb96 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1bb97 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1bb98 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1bb99 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1bb9a USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1bb9b USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1bb9c USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1bb9d USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1bb9e USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1bb9f USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1bba0 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1bba1 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1bba2 USING utf8mb4),'O');
 SET label=REPLACE(label,CONVERT(0xe1bba3 USING utf8mb4),'o');
 SET label=REPLACE(label,CONVERT(0xe1bba4 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xe1bba5 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xe1bba6 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xe1bba7 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xe1bba8 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xe1bba9 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xe1bbaa USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xe1bbab USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xe1bbac USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xe1bbad USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xe1bbae USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xe1bbaf USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xe1bbb0 USING utf8mb4),'U');
 SET label=REPLACE(label,CONVERT(0xe1bbb1 USING utf8mb4),'u');
 SET label=REPLACE(label,CONVERT(0xe1bbb2 USING utf8mb4),'Y');
 SET label=REPLACE(label,CONVERT(0xe1bbb3 USING utf8mb4),'y');
 SET label=REPLACE(label,CONVERT(0xe1bbb4 USING utf8mb4),'Y');
 SET label=REPLACE(label,CONVERT(0xe1bbb5 USING utf8mb4),'y');
 SET label=REPLACE(label,CONVERT(0xe1bbb6 USING utf8mb4),'Y');
 SET label=REPLACE(label,CONVERT(0xe1bbb7 USING utf8mb4),'y');
 SET label=REPLACE(label,CONVERT(0xe1bbb8 USING utf8mb4),'Y');
 SET label=REPLACE(label,CONVERT(0xe1bbb9 USING utf8mb4),'y');
 RETURN TRIM(BOTH '_' FROM REGEXP_REPLACE(UPPER(label),'[^A-Z0-9]+','_'));
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Venue_GetList$$
CREATE PROCEDURE CMS_SP_Venue_GetList(IN p_Keyword VARCHAR(200),
    IN p_Status VARCHAR(20),
    IN p_FromDate DATETIME,
    IN p_ToDate DATETIME,
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Venue_GetList',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords=0; SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageIndex>100000 THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF; SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize; SELECT COUNT(*) INTO p_TotalRecords FROM Venues WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR VenueName LIKE CONCAT('%',p_Keyword,'%') OR VenueAddr LIKE CONCAT('%',p_Keyword,'%')) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR Status=p_Status) AND (p_FromDate IS NULL OR CreatedDate>=p_FromDate) AND (p_ToDate IS NULL OR CreatedDate<=p_ToDate); SELECT * FROM LocalVenueRows WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR VenueName LIKE CONCAT('%',p_Keyword,'%') OR VenueAddr LIKE CONCAT('%',p_Keyword,'%')) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR Status=p_Status) AND (p_FromDate IS NULL OR CreatedDate>=p_FromDate) AND (p_ToDate IS NULL OR CreatedDate<=p_ToDate) ORDER BY VenueID DESC LIMIT pageSize OFFSET skipRows;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Venue_GetById$$
CREATE PROCEDURE CMS_SP_Venue_GetById(IN p_VenueID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Venue_GetById',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM Venues WHERE VenueID=p_VenueID AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Địa điểm không tồn tại'; LEAVE main; END IF; SELECT * FROM LocalVenueRows WHERE VenueID=p_VenueID; SELECT h.* FROM LocalHallRows h WHERE h.VenueId=p_VenueID AND NOT h.IsDeleted ORDER BY h.HallId;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Venue_GetDropdown$$
CREATE PROCEDURE CMS_SP_Venue_GetDropdown(OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Venue_GetDropdown',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    SELECT * FROM LocalVenueRows WHERE NOT IsDeleted AND Status='ACTIVE' ORDER BY VenueName,VenueID;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Venue_Save$$
CREATE PROCEDURE CMS_SP_Venue_Save(IN p_VenueID INT,
    IN p_VenueName VARCHAR(200),
    IN p_VenueAddr VARCHAR(300),
    IN p_ProvinceId INT,
    IN p_Status VARCHAR(20),
    IN p_Note VARCHAR(500),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_NewVenueID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Venue_Save',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewVenueID=0; SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_VenueName),'')='' OR COALESCE(TRIM(p_VenueAddr),'')='' OR p_Status IS NULL OR p_Status NOT IN ('ACTIVE','PAUSED','INACTIVE') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF p_ProvinceId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM Provinces WHERE ProvinceID=p_ProvinceId) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Địa phương không tồn tại'; LEAVE main; END IF;IF p_Status<>'ACTIVE' AND EXISTS(SELECT 1 FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId WHERE h.VenueId=p_VenueID AND NOT h.IsDeleted AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime>NOW()) THEN ROLLBACK; SET p_ResponseCode=-5; SET p_ResponseMessage='Địa điểm còn lịch hoạt động'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM Venues WHERE NOT IsDeleted AND VenueName=TRIM(p_VenueName) AND VenueID<>COALESCE(p_VenueID,0)) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Tên địa điểm bị trùng'; LEAVE main; END IF;
 IF COALESCE(p_VenueID,0)=0 THEN
 INSERT INTO Venues(VenueName,VenueAddr,ProvinceId,Status,Note,CreatedBy) VALUES(TRIM(p_VenueName),p_VenueAddr,p_ProvinceId,p_Status,p_Note,p_UpdatedBy); SET p_NewVenueID=LAST_INSERT_ID();
 ELSE
 IF NOT EXISTS(SELECT 1 FROM Venues WHERE VenueID=p_VenueID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Địa điểm không tồn tại'; LEAVE main; END IF;
 UPDATE Venues SET VenueName=TRIM(p_VenueName),VenueAddr=TRIM(p_VenueAddr),ProvinceId=COALESCE(p_ProvinceId,ProvinceId),Status=p_Status,Note=COALESCE(p_Note,Note),UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE VenueID=p_VenueID;
 SET p_NewVenueID=p_VenueID; END IF;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Venue_Delete$$
CREATE PROCEDURE CMS_SP_Venue_Delete(IN p_VenueID INT,
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Venue_Delete',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Venues WHERE VenueID=p_VenueID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Địa điểm không tồn tại'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM Halls WHERE VenueId=p_VenueID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Địa điểm còn rạp'; LEAVE main; END IF; UPDATE Venues SET IsDeleted=1,Status='INACTIVE',UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE VenueID=p_VenueID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Venue_ChangeStatus$$
CREATE PROCEDURE CMS_SP_Venue_ChangeStatus(IN p_VenueID INT,
    IN p_NewStatus VARCHAR(20),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Venue_ChangeStatus',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF p_NewStatus IS NULL OR p_NewStatus NOT IN ('ACTIVE','PAUSED','INACTIVE') THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Trạng thái không hợp lệ'; LEAVE main; END IF;IF NOT EXISTS(SELECT 1 FROM Venues WHERE VenueID=p_VenueID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-4; SET p_ResponseMessage='Địa điểm không tồn tại'; LEAVE main; END IF;IF p_NewStatus<>'ACTIVE' AND EXISTS(SELECT 1 FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId WHERE h.VenueId=p_VenueID AND NOT h.IsDeleted AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime>NOW()) THEN ROLLBACK; SET p_ResponseCode=-5; SET p_ResponseMessage='Địa điểm còn lịch hoạt động'; LEAVE main; END IF; UPDATE Venues SET Status=p_NewStatus,UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE VenueID=p_VenueID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Hall_GetList$$
CREATE PROCEDURE CMS_SP_Hall_GetList(IN p_Keyword VARCHAR(200),
    IN p_VenueId INT,
    IN p_Status VARCHAR(20),
    IN p_FromDate DATETIME,
    IN p_ToDate DATETIME,
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Hall_GetList',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords=0; SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageIndex>100000 THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF; SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize; SELECT COUNT(*) INTO p_TotalRecords FROM LocalHallRows WHERE NOT IsDeleted AND (p_VenueId IS NULL OR p_VenueId=0 OR VenueId=p_VenueId) AND (p_Keyword IS NULL OR p_Keyword='' OR HallName LIKE CONCAT('%',p_Keyword,'%')) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR DisplayStatus=CASE p_Status WHEN 'DANG_SD' THEN 'IN_USE' WHEN 'CHUA_SD' THEN 'UNUSED' WHEN 'DA_DONG' THEN 'CLOSED' ELSE p_Status END) AND (p_FromDate IS NULL OR CreatedDate>=p_FromDate) AND (p_ToDate IS NULL OR CreatedDate<=p_ToDate); SELECT * FROM LocalHallRows WHERE NOT IsDeleted AND (p_VenueId IS NULL OR p_VenueId=0 OR VenueId=p_VenueId) AND (p_Keyword IS NULL OR p_Keyword='' OR HallName LIKE CONCAT('%',p_Keyword,'%')) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR DisplayStatus=CASE p_Status WHEN 'DANG_SD' THEN 'IN_USE' WHEN 'CHUA_SD' THEN 'UNUSED' WHEN 'DA_DONG' THEN 'CLOSED' ELSE p_Status END) AND (p_FromDate IS NULL OR CreatedDate>=p_FromDate) AND (p_ToDate IS NULL OR CreatedDate<=p_ToDate) ORDER BY HallId DESC LIMIT pageSize OFFSET skipRows;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Hall_GetById$$
CREATE PROCEDURE CMS_SP_Hall_GetById(IN p_HallId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Hall_GetById',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Rạp không tồn tại'; LEAVE main; END IF; SELECT * FROM LocalHallRows WHERE HallId=p_HallId;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Hall_GetSeatMap$$
CREATE PROCEDURE CMS_SP_Hall_GetSeatMap(IN p_HallId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Hall_GetSeatMap',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Rạp không tồn tại'; LEAVE main; END IF; SELECT * FROM LocalSeatRows WHERE HallId=p_HallId ORDER BY RowName,SeatNumber;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_HallSeatType_GetByHall$$
CREATE PROCEDURE CMS_SP_HallSeatType_GetByHall(IN p_HallId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_HallSeatType_GetByHall',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Rạp không tồn tại'; LEAVE main; END IF; SELECT * FROM HallSeatType WHERE HallId=p_HallId AND NOT IsDeleted ORDER BY SortOrder,HallSeatTypeId;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Hall_Save_Wizard$$
CREATE PROCEDURE CMS_SP_Hall_Save_Wizard(IN p_HallId INT,
    IN p_VenueId INT,
    IN p_HallName VARCHAR(200),
    IN p_Capacity INT,
    IN p_Scale VARCHAR(100),
    IN p_BackgroundImageUrl VARCHAR(500),
    IN p_Note VARCHAR(500),
    IN p_Status VARCHAR(20),
    IN p_SeatTypesJson LONGTEXT,
    IN p_UpdatedBy VARCHAR(50),
    OUT p_NewHallId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Hall_Save_Wizard',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewHallId=0; SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE; IF EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Sơ đồ đã được sử dụng; chỉ sửa tên và ghi chú bằng chức năng riêng'; LEAVE main; END IF;
    IF COALESCE(TRIM(p_HallName),'')='' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Tên rạp bắt buộc'; LEAVE main; END IF;IF p_VenueId IS NULL OR p_VenueId<=0 THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Mã địa điểm không hợp lệ'; LEAVE main; END IF;IF NOT EXISTS(SELECT 1 FROM Venues WHERE VenueID=p_VenueId AND NOT IsDeleted AND Status='ACTIVE') THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Địa điểm chưa hoạt động'; LEAVE main; END IF;IF COALESCE(p_HallId,0)>0 AND NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-5; SET p_ResponseMessage='Rạp không tồn tại'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId WHERE h.HallId=p_HallId AND h.VenueId<>p_VenueId) THEN ROLLBACK; SET p_ResponseCode=-9; SET p_ResponseMessage='Không đổi địa điểm rạp đã có lịch'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM Halls WHERE VenueId=p_VenueId AND HallName=TRIM(p_HallName) AND HallId<>COALESCE(p_HallId,0) AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-4; SET p_ResponseMessage='Tên rạp bị trùng'; LEAVE main; END IF;IF p_Status IS NOT NULL AND p_Status NOT IN ('UNUSED','IN_USE','CLOSED') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Trạng thái rạp không hợp lệ'; LEAVE main; END IF;IF p_Status='CLOSED' AND EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId AND NOT IsDeleted AND Status NOT IN ('ENDED','CANCELED')) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Rạp còn lịch hoạt động'; LEAVE main; END IF; IF COALESCE(p_HallId,0)=0 THEN
 INSERT INTO Halls(VenueId,HallName,Capacity,Scale,BackgroundImageUrl,Note,Status,CreatedBy)
 VALUES(p_VenueId,TRIM(p_HallName),IF(COALESCE(p_Capacity,0)<=0,330,p_Capacity),p_Scale,p_BackgroundImageUrl,p_Note,COALESCE(p_Status,'UNUSED'),p_UpdatedBy);
 SET p_NewHallId=LAST_INSERT_ID();
 ELSE SET p_NewHallId=p_HallId;
 UPDATE Halls SET HallName=TRIM(p_HallName),VenueId=p_VenueId,Capacity=IF(COALESCE(p_Capacity,0)<=0,330,p_Capacity),Scale=p_Scale,BackgroundImageUrl=p_BackgroundImageUrl,Note=p_Note,Status=COALESCE(p_Status,Status),UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE HallId=p_HallId; END IF;
 IF p_SeatTypesJson IS NOT NULL AND p_SeatTypesJson<>'' THEN
 IF NOT JSON_VALID(p_SeatTypesJson) THEN ROLLBACK; SET p_ResponseCode=-7; SET p_ResponseMessage='JSON loại ghế không hợp lệ'; LEAVE main; END IF;IF JSON_TYPE(CAST(p_SeatTypesJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-7; SET p_ResponseMessage='Cấu hình loại ghế phải là mảng'; LEAVE main; END IF; DROP TEMPORARY TABLE IF EXISTS LocalP2Types;
 CREATE TEMPORARY TABLE LocalP2Types AS SELECT * FROM JSON_TABLE(p_SeatTypesJson,'$[*]' COLUMNS(TypeID INT PATH '$.HallSeatTypeId' NULL ON EMPTY,TypeName VARCHAR(50) PATH '$.SeatTypeName' NULL ON EMPTY,Price DECIMAL(20,4) PATH '$.DefaultPrice' NULL ON EMPTY,Color VARCHAR(20) PATH '$.Color' NULL ON EMPTY,SortOrder INT PATH '$.SortOrder' DEFAULT '0' ON EMPTY)) t;
 IF EXISTS(SELECT 1 FROM LocalP2Types WHERE COALESCE(TRIM(TypeName),'')='' OR LocalP2SkuSlug(TypeName)='' OR Color IS NULL OR Color NOT REGEXP '^#[0-9A-Fa-f]{6}$') THEN ROLLBACK; SET p_ResponseCode=-7; SET p_ResponseMessage='Loại ghế không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Types GROUP BY TypeName HAVING COUNT(*)>1) THEN ROLLBACK; SET p_ResponseCode=-7; SET p_ResponseMessage='Loại ghế bị trùng'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Types WHERE Price IS NULL OR Price<0 OR Price<>FLOOR(Price) OR Price>9223372036854775807) THEN ROLLBACK; SET p_ResponseCode=-8; SET p_ResponseMessage='Giá mặc định phải là số nguyên không âm'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Types t WHERE t.TypeID IS NOT NULL AND t.TypeID<>0 AND NOT EXISTS(SELECT 1 FROM HallSeatType h WHERE h.HallSeatTypeId=t.TypeID AND h.HallId=p_NewHallId AND h.SeatTypeName=t.TypeName)) THEN ROLLBACK; SET p_ResponseCode=-7; SET p_ResponseMessage='Loại ghế không thuộc rạp'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM HallSeatType t JOIN SeatMap s ON s.HallSeatTypeId=t.HallSeatTypeId WHERE t.HallId=p_NewHallId AND NOT s.IsDeleted AND NOT EXISTS(SELECT 1 FROM LocalP2Types n WHERE n.TypeName=t.SeatTypeName)) THEN ROLLBACK; SET p_ResponseCode=-6; SET p_ResponseMessage='Loại ghế đang được sử dụng'; LEAVE main; END IF; UPDATE Items i JOIN HallSeatType t ON t.ItemID=i.ItemID SET i.Status=0 WHERE t.HallId=p_NewHallId AND NOT EXISTS(SELECT 1 FROM LocalP2Types n WHERE n.TypeName=t.SeatTypeName);
 UPDATE HallSeatType t SET t.IsDeleted=1 WHERE t.HallId=p_NewHallId AND NOT EXISTS(SELECT 1 FROM LocalP2Types n WHERE n.TypeName=t.SeatTypeName);
 INSERT INTO Items(ItemCode,ItemName) SELECT CONCAT('TCK_H',p_NewHallId,'_',LocalP2SkuSlug(TypeName)),CONCAT('Rạp ',p_NewHallId,' - ',TypeName) FROM LocalP2Types
 ON DUPLICATE KEY UPDATE Status=1,IsDeleted=0;
 INSERT INTO HallSeatType(HallId,SeatTypeName,DefaultPrice,Color,SortOrder,ItemID)
 SELECT p_NewHallId,t.TypeName,t.Price,t.Color,t.SortOrder,i.ItemID FROM LocalP2Types t JOIN Items i ON i.ItemCode=CONCAT('TCK_H',p_NewHallId,'_',LocalP2SkuSlug(t.TypeName))
 ON DUPLICATE KEY UPDATE DefaultPrice=VALUES(DefaultPrice),Color=VALUES(Color),SortOrder=VALUES(SortOrder),IsDeleted=0;
 DROP TEMPORARY TABLE LocalP2Types; END IF;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Hall_Insert$$
CREATE PROCEDURE CMS_SP_Hall_Insert(IN p_HallName VARCHAR(200),
    IN p_Note VARCHAR(500),
    IN p_SeatTypesJson LONGTEXT,
    IN p_VenueId INT,
    IN p_CreatedBy VARCHAR(50),
    OUT p_NewHallId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Hall_Insert',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewHallId=0; SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    CALL CMS_SP_Hall_Save_Wizard(0,p_VenueId,p_HallName,330,NULL,NULL,p_Note,'UNUSED',p_SeatTypesJson,p_CreatedBy,p_NewHallId,p_ResponseCode,p_ResponseMessage);
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Hall_Update$$
CREATE PROCEDURE CMS_SP_Hall_Update(IN p_HallId INT,
    IN p_HallName VARCHAR(200),
    IN p_Note VARCHAR(500),
    IN p_SeatTypesJson LONGTEXT,
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode BIGINT,
    OUT p_ResponseMessage VARCHAR(500))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    DECLARE venueID INT; DECLARE capacityValue INT; DECLARE scaleValue VARCHAR(100); DECLARE imageValue VARCHAR(500); DECLARE statusValue VARCHAR(20); DECLARE newHallID INT; DECLARE codeValue INT; DECLARE messageValue VARCHAR(255);
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Hall_Update',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId) THEN  SET p_ResponseCode=-2; SET p_ResponseMessage='Rạp đã có lịch diễn'; LEAVE main; END IF;IF NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Rạp không tồn tại'; LEAVE main; END IF; SELECT h.VenueId,h.Capacity,h.Scale,h.BackgroundImageUrl,h.Status INTO venueID,capacityValue,scaleValue,imageValue,statusValue FROM Halls h WHERE h.HallId=p_HallId;
 CALL CMS_SP_Hall_Save_Wizard(p_HallId,venueID,p_HallName,capacityValue,scaleValue,imageValue,p_Note,statusValue,p_SeatTypesJson,p_UpdatedBy,newHallID,codeValue,messageValue); SET p_ResponseCode=codeValue,p_ResponseMessage=messageValue;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Hall_Delete$$
CREATE PROCEDURE CMS_SP_Hall_Delete(IN p_HallId INT,
    IN p_DeletedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Hall_Delete',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Rạp không tồn tại'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Rạp đã có lịch diễn'; LEAVE main; END IF; UPDATE Halls SET IsDeleted=1,Status='CLOSED',UpdatedDate=NOW(),UpdatedBy=p_DeletedBy WHERE HallId=p_HallId; UPDATE Items i JOIN HallSeatType t ON t.ItemID=i.ItemID SET i.Status=0 WHERE t.HallId=p_HallId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Hall_ChangeStatus$$
CREATE PROCEDURE CMS_SP_Hall_ChangeStatus(IN p_HallId INT,
    IN p_Action VARCHAR(10),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Hall_ChangeStatus',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF p_Action IS NULL OR p_Action NOT IN ('OPEN','CLOSE') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Rạp không tồn tại'; LEAVE main; END IF;IF p_Action='CLOSE' AND EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId AND NOT IsDeleted AND Status<>'CANCELED' AND EndTime>NOW()) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Rạp còn lịch hoạt động'; LEAVE main; END IF; UPDATE Halls SET Status=IF(p_Action='CLOSE','CLOSED',IF(EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId),'IN_USE','UNUSED')),UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE HallId=p_HallId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Hall_ImportSeatMap$$
CREATE PROCEDURE CMS_SP_Hall_ImportSeatMap(IN p_HallId INT,
    IN p_TempHallId INT,
    IN p_SeatsJson LONGTEXT,
    IN p_Mode VARCHAR(10),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode BIGINT,
    OUT p_ResponseMessage VARCHAR(500))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Hall_ImportSeatMap',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Rạp không tồn tại'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Sơ đồ đã được sử dụng cho lịch diễn'; LEAVE main; END IF;IF p_Mode IS NULL OR p_Mode NOT IN ('SAVE','PREVIEW') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Chế độ import không hợp lệ'; LEAVE main; END IF;IF p_SeatsJson IS NULL OR NOT JSON_VALID(p_SeatsJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON ghế không hợp lệ'; LEAVE main; END IF;IF JSON_TYPE(CAST(p_SeatsJson AS JSON))<>'ARRAY' OR JSON_LENGTH(p_SeatsJson)>10000 THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Danh sách ghế không hợp lệ'; LEAVE main; END IF; DROP TEMPORARY TABLE IF EXISTS LocalP2Seats;
 CREATE TEMPORARY TABLE LocalP2Seats AS
 SELECT UPPER(TRIM(COALESCE(j.RowValue,j.RowName,old.RowName))) AS RowName,
 COALESCE(j.NumberValue,j.SeatNumber,old.SeatNumber) AS SeatNumber,
 COALESCE(NULLIF(j.TypeID,0),NULLIF(j.LegacyTypeID,0),named.HallSeatTypeId) AS HallSeatTypeId,
 COALESCE(j.X,template.Pos_X,old.Pos_X) AS Pos_X,COALESCE(j.Y,template.Pos_Y,old.Pos_Y) AS Pos_Y,
 COALESCE(j.W,template.Width,old.Width,20) AS Width,COALESCE(j.H,template.Height,old.Height,20) AS Height,
 COALESCE(j.GridRow,template.GridRow,old.GridRow) AS GridRow,COALESCE(j.GridColumn,template.GridColumn,old.GridColumn) AS GridColumn
 FROM JSON_TABLE(p_SeatsJson,'$[*]' COLUMNS(
 SeatID INT PATH '$.seatId' NULL ON EMPTY,RowValue VARCHAR(5) PATH '$.Row' NULL ON EMPTY,RowName VARCHAR(5) PATH '$.RowName' NULL ON EMPTY,
 NumberValue INT PATH '$.Positon' NULL ON EMPTY,SeatNumber INT PATH '$.SeatNumber' NULL ON EMPTY,
 TypeID INT PATH '$.HallSeatTypeId' NULL ON EMPTY,LegacyTypeID INT PATH '$.typeId' NULL ON EMPTY,TypeName VARCHAR(50) PATH '$.SeatType' NULL ON EMPTY,
 X DECIMAL(18,4) PATH '$.Pos_X' NULL ON EMPTY,Y DECIMAL(18,4) PATH '$.Pos_Y' NULL ON EMPTY,
 W DECIMAL(18,4) PATH '$.Width' NULL ON EMPTY,H DECIMAL(18,4) PATH '$.Height' NULL ON EMPTY,
 GridRow INT PATH '$.GridRow' NULL ON EMPTY,GridColumn INT PATH '$.GridColumn' NULL ON EMPTY)) j
 LEFT JOIN SeatMap old ON old.SeatID=j.SeatID AND old.HallId=p_HallId AND NOT old.IsDeleted
 LEFT JOIN HallSeatType named ON named.HallId=p_HallId AND named.SeatTypeName=j.TypeName AND NOT named.IsDeleted
 LEFT JOIN SeatMap template ON template.HallId=p_TempHallId AND template.RowName=UPPER(TRIM(COALESCE(j.RowValue,j.RowName,old.RowName))) AND template.SeatNumber=COALESCE(j.NumberValue,j.SeatNumber,old.SeatNumber) AND NOT template.IsDeleted;
 IF EXISTS(SELECT 1 FROM LocalP2Seats s WHERE COALESCE(s.RowName,'')='' OR s.SeatNumber IS NULL OR s.SeatNumber<=0 OR s.Width<=0 OR s.Height<=0 OR NOT EXISTS(SELECT 1 FROM HallSeatType t WHERE t.HallSeatTypeId=s.HallSeatTypeId AND t.HallId=p_HallId AND NOT t.IsDeleted)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Vị trí hoặc loại ghế không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Seats GROUP BY RowName,SeatNumber HAVING COUNT(*)>1) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Trùng vị trí ghế'; LEAVE main; END IF; IF p_Mode='SAVE' THEN
 UPDATE SeatMap m SET m.IsDeleted=1 WHERE m.HallId=p_HallId AND NOT EXISTS(SELECT 1 FROM LocalP2Seats s WHERE s.RowName=m.RowName AND s.SeatNumber=m.SeatNumber);
 INSERT INTO SeatMap(HallId,HallSeatTypeId,RowName,SeatNumber,SeatName,Pos_X,Pos_Y,Width,Height,GridRow,GridColumn)
 SELECT p_HallId,HallSeatTypeId,RowName,SeatNumber,CONCAT(RowName,SeatNumber),Pos_X,Pos_Y,Width,Height,GridRow,GridColumn FROM LocalP2Seats
 ON DUPLICATE KEY UPDATE HallSeatTypeId=VALUES(HallSeatTypeId),Pos_X=VALUES(Pos_X),Pos_Y=VALUES(Pos_Y),Width=VALUES(Width),Height=VALUES(Height),GridRow=VALUES(GridRow),GridColumn=VALUES(GridColumn),IsDeleted=0;
 UPDATE Halls SET Capacity=(SELECT COUNT(*) FROM LocalP2Seats),UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE HallId=p_HallId;
 END IF;
 SELECT t.SeatTypeName AS SeatType,t.SeatTypeName,COUNT(*) AS SeatCount,COUNT(*) AS TotalSeats,t.DefaultPrice,t.Color
 FROM LocalP2Seats s JOIN HallSeatType t ON t.HallSeatTypeId=s.HallSeatTypeId GROUP BY t.HallSeatTypeId,t.SeatTypeName,t.DefaultPrice,t.Color ORDER BY t.HallSeatTypeId;
 IF p_Mode='PREVIEW' THEN SELECT s.*,t.SeatTypeName AS SeatType,CONCAT(s.RowName,s.SeatNumber) AS SeatName FROM LocalP2Seats s JOIN HallSeatType t ON t.HallSeatTypeId=s.HallSeatTypeId ORDER BY s.RowName,s.SeatNumber; END IF;
 DROP TEMPORARY TABLE LocalP2Seats;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Hall_UpdateSeatCoordinates$$
CREATE PROCEDURE CMS_SP_Hall_UpdateSeatCoordinates(IN p_HallId INT,
    IN p_CoordinatesJson LONGTEXT,
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Hall_UpdateSeatCoordinates',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Rạp không tồn tại'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Sơ đồ đã được sử dụng cho lịch diễn'; LEAVE main; END IF;IF p_CoordinatesJson IS NULL OR NOT JSON_VALID(p_CoordinatesJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON tọa độ không hợp lệ'; LEAVE main; END IF;IF JSON_TYPE(CAST(p_CoordinatesJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Tọa độ phải là mảng'; LEAVE main; END IF; DROP TEMPORARY TABLE IF EXISTS LocalP2Coordinates;
 CREATE TEMPORARY TABLE LocalP2Coordinates AS SELECT COALESCE(s.SeatID,byname.SeatID) AS SeatID,COALESCE(j.X,j.CanvasX) AS X,COALESCE(j.Y,j.CanvasY) AS Y,j.W,j.H,j.Color
 FROM JSON_TABLE(p_CoordinatesJson,'$[*]' COLUMNS(
 ID INT PATH '$.SeatId' NULL ON EMPTY,ID2 INT PATH '$.SeatID' NULL ON EMPTY,NameValue VARCHAR(20) PATH '$.SeatName' NULL ON EMPTY,CanvasName VARCHAR(20) PATH '$.Name' NULL ON EMPTY,
 RowValue VARCHAR(5) PATH '$.Row' NULL ON EMPTY,NumberValue INT PATH '$.Positon' NULL ON EMPTY,
 X DECIMAL(18,4) PATH '$.Pos_X' NULL ON EMPTY,Y DECIMAL(18,4) PATH '$.Pos_Y' NULL ON EMPTY,CanvasX DECIMAL(18,4) PATH '$.X' NULL ON EMPTY,CanvasY DECIMAL(18,4) PATH '$.Y' NULL ON EMPTY,
 W DECIMAL(18,4) PATH '$.Width' NULL ON EMPTY,H DECIMAL(18,4) PATH '$.Height' NULL ON EMPTY,Color VARCHAR(20) PATH '$.Color' NULL ON EMPTY)) j
 LEFT JOIN SeatMap s ON s.SeatID=COALESCE(j.ID,j.ID2) AND s.HallId=p_HallId AND NOT s.IsDeleted
 LEFT JOIN SeatMap byname ON byname.HallId=p_HallId AND byname.SeatName=COALESCE(j.NameValue,j.CanvasName,CONCAT(j.RowValue,j.NumberValue)) AND NOT byname.IsDeleted;
 IF EXISTS(SELECT 1 FROM LocalP2Coordinates WHERE SeatID IS NULL OR X IS NULL OR Y IS NULL OR W IS NULL OR H IS NULL OR W<=0 OR H<=0) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Tọa độ hoặc mã ghế không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Coordinates GROUP BY SeatID HAVING COUNT(*)>1) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Mã ghế bị trùng'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Coordinates WHERE Color IS NOT NULL AND Color NOT REGEXP '^#[0-9A-Fa-f]{6}$') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Màu loại ghế không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Coordinates c JOIN SeatMap m ON m.SeatID=c.SeatID GROUP BY m.HallSeatTypeId HAVING COUNT(DISTINCT c.Color)>1) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Màu loại ghế không đồng nhất'; LEAVE main; END IF; UPDATE SeatMap m JOIN LocalP2Coordinates c ON c.SeatID=m.SeatID SET m.Pos_X=c.X,m.Pos_Y=c.Y,m.Width=c.W,m.Height=c.H;
 UPDATE HallSeatType t JOIN SeatMap m ON m.HallSeatTypeId=t.HallSeatTypeId JOIN LocalP2Coordinates c ON c.SeatID=m.SeatID SET t.Color=COALESCE(c.Color,t.Color);
 UPDATE Halls SET UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE HallId=p_HallId;
 DROP TEMPORARY TABLE LocalP2Coordinates;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Show_Insert$$
CREATE PROCEDURE CMS_SP_Show_Insert(IN p_ShowCode VARCHAR(50),
    IN p_ShowName VARCHAR(150),
    IN p_SubTitle VARCHAR(255),
    IN p_ShowType VARCHAR(100),
    IN p_TargetAudience VARCHAR(100),
    IN p_Producer VARCHAR(255),
    IN p_SuitableVenue VARCHAR(255),
    IN p_WorkOrigin VARCHAR(255),
    IN p_ShortDescription VARCHAR(500),
    IN p_Description MEDIUMTEXT,
    IN p_CoreValuesJson LONGTEXT,
    IN p_RolesJson LONGTEXT,
    IN p_Status VARCHAR(20),
    IN p_Director VARCHAR(100),
    IN p_Performers VARCHAR(500),
    IN p_AvatarUrl VARCHAR(500),
    IN p_PosterUrl VARCHAR(500),
    IN p_TrailerUrl VARCHAR(500),
    IN p_Duration INT,
    IN p_CategoryIdsJson LONGTEXT,
    IN p_GalleryUrlsJson LONGTEXT,
    IN p_CreatedBy VARCHAR(50),
    OUT p_NewShowId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_Insert',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewShowId=0; SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_ShowName),'')='' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Tên show bắt buộc'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' AND NOT JSON_VALID(p_CategoryIdsJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' AND JSON_TYPE(CAST(p_CategoryIdsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_GalleryUrlsJson IS NOT NULL AND p_GalleryUrlsJson<>'' AND NOT JSON_VALID(p_GalleryUrlsJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_GalleryUrlsJson IS NOT NULL AND p_GalleryUrlsJson<>'' AND JSON_TYPE(CAST(p_GalleryUrlsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_CoreValuesJson IS NOT NULL AND p_CoreValuesJson<>'' AND NOT JSON_VALID(p_CoreValuesJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_CoreValuesJson IS NOT NULL AND p_CoreValuesJson<>'' AND JSON_TYPE(CAST(p_CoreValuesJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_RolesJson IS NOT NULL AND p_RolesJson<>'' AND NOT JSON_VALID(p_RolesJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_RolesJson IS NOT NULL AND p_RolesJson<>'' AND JSON_TYPE(CAST(p_RolesJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' THEN
 IF EXISTS(SELECT 1 FROM JSON_TABLE(p_CategoryIdsJson,'$[*]' COLUMNS(ID INT PATH '$' ERROR ON ERROR)) t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowCategories c WHERE c.CategoryID=t.ID)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Thể loại không tồn tại'; LEAVE main; END IF; END IF;IF p_ShowCode IS NOT NULL AND TRIM(p_ShowCode)<>'' AND EXISTS(SELECT 1 FROM Shows WHERE ShowCode=TRIM(p_ShowCode)) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Mã show bị trùng'; LEAVE main; END IF;IF p_Status IS NOT NULL AND p_Status<>'DRAFT' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Show mới phải là nháp'; LEAVE main; END IF; INSERT INTO Shows(ShowCode,ShowName,SubTitle,ShowType,TargetAudience,Producer,SuitableVenue,WorkOrigin,ShortDescription,Description,CoreValuesJson,RolesJson,Director,Performers,AvatarUrl,PosterUrl,TrailerUrl,Status,CreatedBy) VALUES(COALESCE(NULLIF(TRIM(p_ShowCode),''),CONCAT('LOCAL_',REPLACE(UUID(),'-',''))),p_ShowName,p_SubTitle,p_ShowType,p_TargetAudience,p_Producer,p_SuitableVenue,p_WorkOrigin,p_ShortDescription,p_Description,NULLIF(p_CoreValuesJson,''),NULLIF(p_RolesJson,''),p_Director,p_Performers,p_AvatarUrl,p_PosterUrl,p_TrailerUrl,COALESCE(p_Status,'DRAFT'),p_CreatedBy); SET p_NewShowId=LAST_INSERT_ID(); IF p_CategoryIdsJson IS NOT NULL THEN DELETE FROM ShowCategoryMapping WHERE ShowID=p_NewShowId;
 INSERT INTO ShowCategoryMapping(ShowID,CategoryID) SELECT DISTINCT p_NewShowId,t.ID FROM JSON_TABLE(COALESCE(NULLIF(p_CategoryIdsJson,''),'[]'),'$[*]' COLUMNS(ID INT PATH '$')) t; END IF;
 IF p_GalleryUrlsJson IS NOT NULL THEN DELETE FROM ShowGallery WHERE ShowID=p_NewShowId;
 INSERT INTO ShowGallery(ShowID,ImageUrl,SortOrder) SELECT p_NewShowId,t.Url,t.Ord FROM JSON_TABLE(COALESCE(NULLIF(p_GalleryUrlsJson,''),'[]'),'$[*]' COLUMNS(Ord FOR ORDINALITY,Url VARCHAR(500) PATH '$' ERROR ON ERROR)) t WHERE COALESCE(TRIM(t.Url),'')<>''; END IF;
    INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) SELECT 'SHOW',p_NewShowId,'INSERT',p_CreatedBy,JSON_OBJECT('status',Status,'deleted',IsDeleted) FROM Shows WHERE ShowID=p_NewShowId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Show_Update$$
CREATE PROCEDURE CMS_SP_Show_Update(IN p_ShowId INT,
    IN p_ShowCode VARCHAR(50),
    IN p_ShowName VARCHAR(150),
    IN p_SubTitle VARCHAR(255),
    IN p_ShowType VARCHAR(100),
    IN p_TargetAudience VARCHAR(100),
    IN p_Producer VARCHAR(255),
    IN p_SuitableVenue VARCHAR(255),
    IN p_WorkOrigin VARCHAR(255),
    IN p_ShortDescription VARCHAR(500),
    IN p_Description MEDIUMTEXT,
    IN p_CoreValuesJson LONGTEXT,
    IN p_RolesJson LONGTEXT,
    IN p_Director VARCHAR(100),
    IN p_Performers VARCHAR(500),
    IN p_AvatarUrl VARCHAR(500),
    IN p_PosterUrl VARCHAR(500),
    IN p_TrailerUrl VARCHAR(500),
    IN p_Duration INT,
    IN p_CategoryIdsJson LONGTEXT,
    IN p_GalleryUrlsJson LONGTEXT,
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_Update',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_ShowName),'')='' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Tên show bắt buộc'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' AND NOT JSON_VALID(p_CategoryIdsJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' AND JSON_TYPE(CAST(p_CategoryIdsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_GalleryUrlsJson IS NOT NULL AND p_GalleryUrlsJson<>'' AND NOT JSON_VALID(p_GalleryUrlsJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_GalleryUrlsJson IS NOT NULL AND p_GalleryUrlsJson<>'' AND JSON_TYPE(CAST(p_GalleryUrlsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_CoreValuesJson IS NOT NULL AND p_CoreValuesJson<>'' AND NOT JSON_VALID(p_CoreValuesJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_CoreValuesJson IS NOT NULL AND p_CoreValuesJson<>'' AND JSON_TYPE(CAST(p_CoreValuesJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_RolesJson IS NOT NULL AND p_RolesJson<>'' AND NOT JSON_VALID(p_RolesJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_RolesJson IS NOT NULL AND p_RolesJson<>'' AND JSON_TYPE(CAST(p_RolesJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' THEN
 IF EXISTS(SELECT 1 FROM JSON_TABLE(p_CategoryIdsJson,'$[*]' COLUMNS(ID INT PATH '$' ERROR ON ERROR)) t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowCategories c WHERE c.CategoryID=t.ID)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Thể loại không tồn tại'; LEAVE main; END IF; END IF;IF NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Show không tồn tại'; LEAVE main; END IF;IF p_ShowCode IS NOT NULL AND TRIM(p_ShowCode)<>'' AND EXISTS(SELECT 1 FROM Shows WHERE ShowCode=TRIM(p_ShowCode) AND ShowID<>p_ShowId) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Mã show bị trùng'; LEAVE main; END IF; UPDATE Shows SET ShowCode=COALESCE(NULLIF(TRIM(p_ShowCode),''),ShowCode),ShowName=p_ShowName,SubTitle=p_SubTitle,ShowType=p_ShowType,TargetAudience=p_TargetAudience,Producer=p_Producer,SuitableVenue=p_SuitableVenue,WorkOrigin=p_WorkOrigin,ShortDescription=p_ShortDescription,Description=p_Description,CoreValuesJson=NULLIF(p_CoreValuesJson,''),RolesJson=NULLIF(p_RolesJson,''),Director=p_Director,Performers=p_Performers,AvatarUrl=p_AvatarUrl,PosterUrl=p_PosterUrl,TrailerUrl=p_TrailerUrl,LastModified=NOW(),ModifiedBy=p_ModifiedBy WHERE ShowID=p_ShowId; IF p_CategoryIdsJson IS NOT NULL THEN DELETE FROM ShowCategoryMapping WHERE ShowID=p_ShowId;
 INSERT INTO ShowCategoryMapping(ShowID,CategoryID) SELECT DISTINCT p_ShowId,t.ID FROM JSON_TABLE(COALESCE(NULLIF(p_CategoryIdsJson,''),'[]'),'$[*]' COLUMNS(ID INT PATH '$')) t; END IF;
 IF p_GalleryUrlsJson IS NOT NULL THEN DELETE FROM ShowGallery WHERE ShowID=p_ShowId;
 INSERT INTO ShowGallery(ShowID,ImageUrl,SortOrder) SELECT p_ShowId,t.Url,t.Ord FROM JSON_TABLE(COALESCE(NULLIF(p_GalleryUrlsJson,''),'[]'),'$[*]' COLUMNS(Ord FOR ORDINALITY,Url VARCHAR(500) PATH '$' ERROR ON ERROR)) t WHERE COALESCE(TRIM(t.Url),'')<>''; END IF;
    INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) SELECT 'SHOW',p_ShowId,'UPDATE',p_ModifiedBy,JSON_OBJECT('status',Status,'deleted',IsDeleted) FROM Shows WHERE ShowID=p_ShowId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Show_GetById$$
CREATE PROCEDURE CMS_SP_Show_GetById(IN p_ShowId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_GetById',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Show không tồn tại'; LEAVE main; END IF; SELECT * FROM LocalShowRows WHERE ShowID=p_ShowId;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Show_GetCategories$$
CREATE PROCEDURE CMS_SP_Show_GetCategories(IN p_ShowId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_GetCategories',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Show không tồn tại'; LEAVE main; END IF; SELECT c.* FROM ShowCategories c JOIN ShowCategoryMapping m ON m.CategoryID=c.CategoryID WHERE m.ShowID=p_ShowId ORDER BY c.CategoryID;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Category_GetList$$
CREATE PROCEDURE CMS_SP_Category_GetList(OUT p_ResponseCode INT)
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Category_GetList',localErrorNumber,localErrorState); SET p_ResponseCode=-99; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1;
    
    SELECT c.*,(SELECT COUNT(*) FROM ShowCategoryMapping m JOIN Shows s ON s.ShowID=m.ShowID WHERE m.CategoryID=c.CategoryID AND NOT s.IsDeleted) AS ShowCount FROM ShowCategories c ORDER BY c.CategoryID;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Show_GetList$$
CREATE PROCEDURE CMS_SP_Show_GetList(IN p_Keyword VARCHAR(100),
    IN p_ShowType VARCHAR(100),
    IN p_TargetAudience VARCHAR(100),
    IN p_CategoryId INT,
    IN p_Status VARCHAR(20),
    IN p_FromDate DATETIME,
    IN p_ToDate DATETIME,
    IN p_PageIndex INT,
    IN p_PageSize INT,
    IN p_ReturnResultSet TINYINT(1),
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_GetList',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords=0; SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageIndex>100000 THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF; SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize; SELECT COUNT(*) INTO p_TotalRecords FROM LocalShowRows WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR ShowName LIKE CONCAT('%',p_Keyword,'%') OR ShowCode LIKE CONCAT('%',p_Keyword,'%')) AND (p_ShowType IS NULL OR p_ShowType='' OR ShowType=p_ShowType) AND (p_TargetAudience IS NULL OR p_TargetAudience='' OR TargetAudience=p_TargetAudience) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR Status=p_Status) AND (COALESCE(p_CategoryId,0)=0 OR EXISTS(SELECT 1 FROM ShowCategoryMapping m WHERE m.ShowID=LocalShowRows.ShowID AND m.CategoryID=p_CategoryId)) AND ((p_FromDate IS NULL AND p_ToDate IS NULL) OR EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=LocalShowRows.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND (p_FromDate IS NULL OR s.StartTime>=p_FromDate) AND (p_ToDate IS NULL OR s.StartTime<=p_ToDate))); IF COALESCE(p_ReturnResultSet,1)=1 THEN SELECT * FROM LocalShowRows WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR ShowName LIKE CONCAT('%',p_Keyword,'%') OR ShowCode LIKE CONCAT('%',p_Keyword,'%')) AND (p_ShowType IS NULL OR p_ShowType='' OR ShowType=p_ShowType) AND (p_TargetAudience IS NULL OR p_TargetAudience='' OR TargetAudience=p_TargetAudience) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR Status=p_Status) AND (COALESCE(p_CategoryId,0)=0 OR EXISTS(SELECT 1 FROM ShowCategoryMapping m WHERE m.ShowID=LocalShowRows.ShowID AND m.CategoryID=p_CategoryId)) AND ((p_FromDate IS NULL AND p_ToDate IS NULL) OR EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=LocalShowRows.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND (p_FromDate IS NULL OR s.StartTime>=p_FromDate) AND (p_ToDate IS NULL OR s.StartTime<=p_ToDate))) ORDER BY ShowID DESC LIMIT pageSize OFFSET skipRows; END IF;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Show_AssignCategories$$
CREATE PROCEDURE CMS_SP_Show_AssignCategories(IN p_ShowId INT,
    IN p_CategoryIdsJson LONGTEXT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_AssignCategories',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Show không tồn tại'; LEAVE main; END IF;IF p_CategoryIdsJson IS NULL OR NOT JSON_VALID(p_CategoryIdsJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON thể loại không hợp lệ'; LEAVE main; END IF;IF JSON_TYPE(CAST(p_CategoryIdsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Thể loại phải là mảng'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' THEN
 IF EXISTS(SELECT 1 FROM JSON_TABLE(p_CategoryIdsJson,'$[*]' COLUMNS(ID INT PATH '$' ERROR ON ERROR)) t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowCategories c WHERE c.CategoryID=t.ID)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Thể loại không tồn tại'; LEAVE main; END IF; END IF; INSERT INTO ShowCategoryMapping(ShowID,CategoryID) SELECT DISTINCT p_ShowId,t.ID FROM JSON_TABLE(p_CategoryIdsJson,'$[*]' COLUMNS(ID INT PATH '$')) t WHERE NOT EXISTS(SELECT 1 FROM ShowCategoryMapping m WHERE m.ShowID=p_ShowId AND m.CategoryID=t.ID);
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Show_RemoveCategories$$
CREATE PROCEDURE CMS_SP_Show_RemoveCategories(IN p_ShowId INT,
    IN p_CategoryIdsJson LONGTEXT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_RemoveCategories',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Show không tồn tại'; LEAVE main; END IF;IF p_CategoryIdsJson IS NULL OR NOT JSON_VALID(p_CategoryIdsJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON thể loại không hợp lệ'; LEAVE main; END IF;IF JSON_TYPE(CAST(p_CategoryIdsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Thể loại phải là mảng'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' THEN
 IF EXISTS(SELECT 1 FROM JSON_TABLE(p_CategoryIdsJson,'$[*]' COLUMNS(ID INT PATH '$' ERROR ON ERROR)) t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowCategories c WHERE c.CategoryID=t.ID)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Thể loại không tồn tại'; LEAVE main; END IF; END IF; DELETE m FROM ShowCategoryMapping m JOIN JSON_TABLE(p_CategoryIdsJson,'$[*]' COLUMNS(ID INT PATH '$')) t ON t.ID=m.CategoryID WHERE m.ShowID=p_ShowId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Show_ReplaceCategories$$
CREATE PROCEDURE CMS_SP_Show_ReplaceCategories(IN p_ShowId INT,
    IN p_CategoryIdsJson LONGTEXT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_ReplaceCategories',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Show không tồn tại'; LEAVE main; END IF;IF p_CategoryIdsJson IS NULL OR NOT JSON_VALID(p_CategoryIdsJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON thể loại không hợp lệ'; LEAVE main; END IF;IF JSON_TYPE(CAST(p_CategoryIdsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Thể loại phải là mảng'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' THEN
 IF EXISTS(SELECT 1 FROM JSON_TABLE(p_CategoryIdsJson,'$[*]' COLUMNS(ID INT PATH '$' ERROR ON ERROR)) t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowCategories c WHERE c.CategoryID=t.ID)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Thể loại không tồn tại'; LEAVE main; END IF; END IF; DELETE FROM ShowCategoryMapping WHERE ShowID=p_ShowId; INSERT INTO ShowCategoryMapping(ShowID,CategoryID) SELECT DISTINCT p_ShowId,t.ID FROM JSON_TABLE(p_CategoryIdsJson,'$[*]' COLUMNS(ID INT PATH '$')) t WHERE NOT EXISTS(SELECT 1 FROM ShowCategoryMapping m WHERE m.ShowID=p_ShowId AND m.CategoryID=t.ID);
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Show_Delete$$
CREATE PROCEDURE CMS_SP_Show_Delete(IN p_ShowId INT,
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_Delete',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Show không tồn tại'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM ShowSchedules WHERE ShowID=p_ShowId) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Show đã có lịch diễn'; LEAVE main; END IF; UPDATE Shows SET IsDeleted=1,LastModified=NOW(),ModifiedBy=p_ModifiedBy WHERE ShowID=p_ShowId;
    INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) SELECT 'SHOW',p_ShowId,'DELETE',p_ModifiedBy,JSON_OBJECT('status',Status,'deleted',IsDeleted) FROM Shows WHERE ShowID=p_ShowId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Show_ChangeStatus$$
CREATE PROCEDURE CMS_SP_Show_ChangeStatus(IN p_ShowId INT,
    IN p_Status VARCHAR(20),
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_ChangeStatus',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Show không tồn tại'; LEAVE main; END IF;IF p_Status IS NULL OR p_Status NOT IN ('DRAFT','READY','CLOSED') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Trạng thái không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND ((Status='READY' AND p_Status='DRAFT') OR (Status='CLOSED' AND p_Status<>'CLOSED') OR (Status='DRAFT' AND p_Status='CLOSED'))) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Không cho phép chuyển trạng thái'; LEAVE main; END IF;IF p_Status='CLOSED' AND EXISTS(SELECT 1 FROM ShowSchedules WHERE ShowID=p_ShowId AND NOT IsDeleted AND Status<>'CANCELED' AND EndTime>NOW()) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Show còn lịch hoạt động'; LEAVE main; END IF; UPDATE Shows SET Status=p_Status,LastModified=NOW(),ModifiedBy=p_ModifiedBy WHERE ShowID=p_ShowId;
    INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) SELECT 'SHOW',p_ShowId,'CHANGESTATUS',p_ModifiedBy,JSON_OBJECT('status',Status,'deleted',IsDeleted) FROM Shows WHERE ShowID=p_ShowId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_Insert$$
CREATE PROCEDURE CMS_SP_Schedule_Insert(IN p_ShowId INT,
    IN p_HallId INT,
    IN p_StartTime DATETIME,
    IN p_EndTime DATETIME,
    IN p_OpenSaleTime DATETIME,
    IN p_CloseSaleTime DATETIME,
    IN p_CheckInTime DATETIME,
    IN p_CheckInEndTime DATETIME,
    IN p_Duration INT,
    IN p_ResponsibleStaff VARCHAR(200),
    IN p_Notes VARCHAR(500),
    IN p_CreatedBy VARCHAR(50),
    OUT p_NewScheduleId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_Insert',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công'; SET p_NewScheduleId=0;
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND Status='READY' AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Show chưa sẵn sàng'; LEAVE main; END IF;
IF NOT EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=p_HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Rạp chưa hoạt động'; LEAVE main; END IF;
IF NOT EXISTS(SELECT 1 FROM SeatMap WHERE HallId=p_HallId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Rạp chưa có ghế'; LEAVE main; END IF;
SET endValue=COALESCE(p_EndTime,DATE_ADD(p_StartTime,INTERVAL p_Duration MINUTE));
 SET closeValue=COALESCE(p_CloseSaleTime,p_StartTime); SET openValue=COALESCE(p_OpenSaleTime,NOW());
IF p_StartTime IS NULL OR endValue IS NULL OR p_Duration IS NULL OR p_Duration<=0 OR p_Duration<>TIMESTAMPDIFF(MINUTE,p_StartTime,endValue) OR NOT(openValue<closeValue AND closeValue<=p_StartTime AND p_StartTime<endValue) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Cửa sổ thời gian không hợp lệ'; LEAVE main; END IF;
IF (p_CheckInTime IS NULL)<>(p_CheckInEndTime IS NULL) OR (p_CheckInTime IS NOT NULL AND (p_CheckInTime>=p_CheckInEndTime OR p_CheckInEndTime>endValue)) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Cửa sổ check-in không hợp lệ'; LEAVE main; END IF;
IF EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId AND NOT IsDeleted AND Status<>'CANCELED' AND StartTime<endValue AND EndTime>p_StartTime) THEN ROLLBACK; SET p_ResponseCode=-409,p_ResponseMessage='Rạp bị trùng lịch'; LEAVE main; END IF;
INSERT INTO ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,CheckInTime,CheckInEndTime,Duration,ResponsibleStaff,Notes,Status,CreatedBy) VALUES(p_ShowId,p_HallId,p_StartTime,endValue,openValue,closeValue,p_CheckInTime,p_CheckInEndTime,p_Duration,p_ResponsibleStaff,p_Notes,'READY',p_CreatedBy); SET p_NewScheduleId=LAST_INSERT_ID(); SET scheduleValue=p_NewScheduleId;
DELETE FROM LocalScheduleSeatSnapshots WHERE ScheduleId=scheduleValue;
 DELETE FROM LocalScheduleTypeSnapshots WHERE ScheduleId=scheduleValue;
 DELETE FROM LocalScheduleSnapshots WHERE ScheduleId=scheduleValue;
 INSERT INTO LocalScheduleSnapshots(ScheduleId,HallId,HallName,Capacity,BackgroundImageUrl,CaptureSource)
 SELECT scheduleValue,HallId,HallName,Capacity,BackgroundImageUrl,'SAVE' FROM Halls WHERE HallId=p_HallId;
 INSERT INTO LocalScheduleTypeSnapshots SELECT scheduleValue,HallSeatTypeId,SeatTypeName,DefaultPrice,Color,SortOrder,ItemID FROM HallSeatType WHERE HallId=p_HallId AND NOT IsDeleted;
 INSERT INTO LocalScheduleSeatSnapshots SELECT scheduleValue,SeatID,HallId,HallSeatTypeId,RowName,SeatNumber,SeatName,HtmlCssClass,GridRow,GridColumn,Pos_X,Pos_Y,Width,Height FROM SeatMap WHERE HallId=p_HallId AND NOT IsDeleted;
INSERT INTO ShowSeats(ScheduleId,SeatID) SELECT scheduleValue,m.SeatID FROM LocalScheduleSeatSnapshots m WHERE m.ScheduleId=scheduleValue AND NOT EXISTS(SELECT 1 FROM ShowSeats ss WHERE ss.ScheduleId=scheduleValue AND ss.SeatID=m.SeatID);
 INSERT INTO SchedulePrices(ScheduleId,ItemID,Price) SELECT scheduleValue,t.ItemID,t.DefaultPrice FROM LocalScheduleTypeSnapshots t WHERE t.ScheduleId=scheduleValue AND NOT EXISTS(SELECT 1 FROM SchedulePrices p WHERE p.ScheduleId=scheduleValue AND p.ItemID=t.ItemID);
INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(scheduleValue,'INSERT',p_CreatedBy);
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_Update$$
CREATE PROCEDURE CMS_SP_Schedule_Update(IN p_ScheduleId INT,
    IN p_HallId INT,
    IN p_StartTime DATETIME,
    IN p_EndTime DATETIME,
    IN p_OpenSaleTime DATETIME,
    IN p_CloseSaleTime DATETIME,
    IN p_CheckInTime DATETIME,
    IN p_CheckInEndTime DATETIME,
    IN p_Duration INT,
    IN p_ResponsibleStaff VARCHAR(200),
    IN p_Notes VARCHAR(500),
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode BIGINT,
    OUT p_ResponseMessage VARCHAR(500))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_Update',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus NOT IN ('READY','OPEN_SALE','PAUSED','SOLD_OUT') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Trạng thái lịch chỉ cho phép xem'; LEAVE main; END IF;
IF effectiveStatus<>'READY' OR LocalScheduleHasTransactions(p_ScheduleId) THEN
IF EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND (NOT(p_HallId <=> HallId) OR NOT(p_StartTime <=> StartTime) OR NOT(p_EndTime <=> EndTime) OR NOT(p_OpenSaleTime <=> OpenSaleTime) OR NOT(p_CloseSaleTime <=> CloseSaleTime) OR NOT(p_CheckInTime <=> CheckInTime) OR NOT(p_CheckInEndTime <=> CheckInEndTime) OR NOT(p_Duration <=> Duration))) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Chỉ được sửa ghi chú và người phụ trách'; LEAVE main; END IF;
UPDATE ShowSchedules SET ResponsibleStaff=p_ResponsibleStaff,Notes=p_Notes,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'METADATA',p_ModifiedBy); COMMIT; LEAVE main; END IF;
IF p_HallId<>(SELECT HallId FROM ShowSchedules WHERE ScheduleId=p_ScheduleId) AND EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status='BLOCKED') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Không đổi rạp khi còn ghế khóa'; LEAVE main; END IF;
IF NOT EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=p_HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Rạp chưa hoạt động'; LEAVE main; END IF;
IF NOT EXISTS(SELECT 1 FROM SeatMap WHERE HallId=p_HallId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Rạp chưa có ghế'; LEAVE main; END IF;
SET endValue=COALESCE(p_EndTime,DATE_ADD(p_StartTime,INTERVAL p_Duration MINUTE));
 SET closeValue=COALESCE(p_CloseSaleTime,p_StartTime); SET openValue=COALESCE(p_OpenSaleTime,NOW());
IF p_StartTime IS NULL OR endValue IS NULL OR p_Duration IS NULL OR p_Duration<=0 OR p_Duration<>TIMESTAMPDIFF(MINUTE,p_StartTime,endValue) OR NOT(openValue<closeValue AND closeValue<=p_StartTime AND p_StartTime<endValue) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Cửa sổ thời gian không hợp lệ'; LEAVE main; END IF;
IF (p_CheckInTime IS NULL)<>(p_CheckInEndTime IS NULL) OR (p_CheckInTime IS NOT NULL AND (p_CheckInTime>=p_CheckInEndTime OR p_CheckInEndTime>endValue)) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Cửa sổ check-in không hợp lệ'; LEAVE main; END IF;
IF EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId AND NOT IsDeleted AND Status<>'CANCELED' AND StartTime<endValue AND EndTime>p_StartTime AND ScheduleId<>p_ScheduleId) THEN ROLLBACK; SET p_ResponseCode=-409,p_ResponseMessage='Rạp bị trùng lịch'; LEAVE main; END IF;
SET scheduleValue=p_ScheduleId;
 IF p_HallId<>(SELECT HallId FROM ShowSchedules WHERE ScheduleId=p_ScheduleId) THEN
 DELETE FROM ShowSeats WHERE ScheduleId=p_ScheduleId; DELETE FROM SchedulePrices WHERE ScheduleId=p_ScheduleId; END IF;
 UPDATE ShowSchedules SET HallId=p_HallId,StartTime=p_StartTime,EndTime=endValue,OpenSaleTime=openValue,CloseSaleTime=closeValue,CheckInTime=p_CheckInTime,CheckInEndTime=p_CheckInEndTime,Duration=p_Duration,ResponsibleStaff=p_ResponsibleStaff,Notes=p_Notes,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId;
DELETE FROM LocalScheduleSeatSnapshots WHERE ScheduleId=scheduleValue;
 DELETE FROM LocalScheduleTypeSnapshots WHERE ScheduleId=scheduleValue;
 DELETE FROM LocalScheduleSnapshots WHERE ScheduleId=scheduleValue;
 INSERT INTO LocalScheduleSnapshots(ScheduleId,HallId,HallName,Capacity,BackgroundImageUrl,CaptureSource)
 SELECT scheduleValue,HallId,HallName,Capacity,BackgroundImageUrl,'SAVE' FROM Halls WHERE HallId=p_HallId;
 INSERT INTO LocalScheduleTypeSnapshots SELECT scheduleValue,HallSeatTypeId,SeatTypeName,DefaultPrice,Color,SortOrder,ItemID FROM HallSeatType WHERE HallId=p_HallId AND NOT IsDeleted;
 INSERT INTO LocalScheduleSeatSnapshots SELECT scheduleValue,SeatID,HallId,HallSeatTypeId,RowName,SeatNumber,SeatName,HtmlCssClass,GridRow,GridColumn,Pos_X,Pos_Y,Width,Height FROM SeatMap WHERE HallId=p_HallId AND NOT IsDeleted;
INSERT INTO ShowSeats(ScheduleId,SeatID) SELECT scheduleValue,m.SeatID FROM LocalScheduleSeatSnapshots m WHERE m.ScheduleId=scheduleValue AND NOT EXISTS(SELECT 1 FROM ShowSeats ss WHERE ss.ScheduleId=scheduleValue AND ss.SeatID=m.SeatID);
 INSERT INTO SchedulePrices(ScheduleId,ItemID,Price) SELECT scheduleValue,t.ItemID,t.DefaultPrice FROM LocalScheduleTypeSnapshots t WHERE t.ScheduleId=scheduleValue AND NOT EXISTS(SELECT 1 FROM SchedulePrices p WHERE p.ScheduleId=scheduleValue AND p.ItemID=t.ItemID);
INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(scheduleValue,'UPDATE',p_ModifiedBy);
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_GetList$$
CREATE PROCEDURE CMS_SP_Schedule_GetList(IN p_ShowId INT,
    IN p_HallId INT,
    IN p_Keyword VARCHAR(100),
    IN p_Status VARCHAR(50),
    IN p_FromDate DATETIME,
    IN p_ToDate DATETIME,
    IN p_PageIndex INT,
    IN p_PageSize INT,
    IN p_ReturnResultSet TINYINT(1),
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_GetList',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords=0; SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageIndex>100000 THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF; SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize; SELECT COUNT(*) INTO p_TotalRecords FROM LocalScheduleRows WHERE NOT IsDeleted AND (COALESCE(p_ShowId,0)=0 OR ShowID=p_ShowId) AND (COALESCE(p_HallId,0)=0 OR HallId=p_HallId) AND (p_Keyword IS NULL OR p_Keyword='' OR ShowName LIKE CONCAT('%',p_Keyword,'%') OR HallName LIKE CONCAT('%',p_Keyword,'%')) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR Status=p_Status) AND (p_FromDate IS NULL OR StartTime>=p_FromDate) AND (p_ToDate IS NULL OR StartTime<=p_ToDate); IF COALESCE(p_ReturnResultSet,1)=1 THEN SELECT * FROM LocalScheduleRows WHERE NOT IsDeleted AND (COALESCE(p_ShowId,0)=0 OR ShowID=p_ShowId) AND (COALESCE(p_HallId,0)=0 OR HallId=p_HallId) AND (p_Keyword IS NULL OR p_Keyword='' OR ShowName LIKE CONCAT('%',p_Keyword,'%') OR HallName LIKE CONCAT('%',p_Keyword,'%')) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR Status=p_Status) AND (p_FromDate IS NULL OR StartTime>=p_FromDate) AND (p_ToDate IS NULL OR StartTime<=p_ToDate) ORDER BY StartTime,ScheduleId LIMIT pageSize OFFSET skipRows; END IF;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_GetById$$
CREATE PROCEDURE CMS_SP_Schedule_GetById(IN p_ScheduleId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_GetById',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
 SELECT * FROM LocalScheduleRows WHERE ScheduleId=p_ScheduleId;
 SELECT t.HallSeatTypeId,t.Color,t.DefaultPrice,(p.Price<>t.DefaultPrice) AS IsOverridePrice,p.ItemID AS ItemPriceID,p.ItemID,i.ItemCode,t.SeatTypeName,p.Price,p.ValidFrom FROM SchedulePrices p JOIN Items i ON i.ItemID=p.ItemID JOIN LocalScheduleTypeSnapshots t ON t.ItemID=p.ItemID AND t.ScheduleId=p.ScheduleId WHERE p.ScheduleId=p_ScheduleId ORDER BY t.SortOrder,t.HallSeatTypeId;
 SELECT CAST(NULL AS SIGNED) AS RuleId,CAST(NULL AS CHAR) AS RuleName WHERE FALSE;
 SELECT * FROM ScheduleActionLog WHERE ScheduleId=p_ScheduleId ORDER BY LogID DESC;
 SELECT s.ShowSeatID,m.SeatName,t.SeatTypeName,s.Status,s.LockReason,s.LockedBy,s.LockedAt FROM ShowSeats s JOIN LocalScheduleSeatSnapshots m ON m.SeatID=s.SeatID AND m.ScheduleId=s.ScheduleId JOIN LocalScheduleTypeSnapshots t ON t.HallSeatTypeId=m.HallSeatTypeId AND t.ScheduleId=m.ScheduleId WHERE s.ScheduleId=p_ScheduleId AND s.Status='BLOCKED' ORDER BY s.ShowSeatID;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_GetCalendar$$
CREATE PROCEDURE CMS_SP_Schedule_GetCalendar(IN p_Year INT,
    IN p_Month INT,
    IN p_ShowId INT,
    IN p_HallId INT,
    IN p_Status VARCHAR(20),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_GetCalendar',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF p_Year IS NULL OR p_Year<2000 OR p_Year>2200 OR p_Month IS NULL OR p_Month<1 OR p_Month>12 THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF; SELECT DATE(StartTime) AS PerformDate,COUNT(*) AS ScheduleCount,JSON_ARRAYAGG(JSON_OBJECT('ScheduleId',ScheduleId,'ShowName',ShowName,'StartTime',StartTime,'Status',Status)) AS SchedulesJson FROM LocalScheduleRows WHERE NOT IsDeleted AND YEAR(StartTime)=p_Year AND MONTH(StartTime)=p_Month AND (COALESCE(p_ShowId,0)=0 OR ShowID=p_ShowId) AND (COALESCE(p_HallId,0)=0 OR HallId=p_HallId) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR Status=p_Status) GROUP BY DATE(StartTime) ORDER BY PerformDate; SELECT s.*,DATE(s.StartTime) AS PerformDate FROM LocalScheduleRows s WHERE NOT IsDeleted AND YEAR(StartTime)=p_Year AND MONTH(StartTime)=p_Month AND (COALESCE(p_ShowId,0)=0 OR ShowID=p_ShowId) AND (COALESCE(p_HallId,0)=0 OR HallId=p_HallId) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR Status=p_Status) ORDER BY StartTime,ScheduleId;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_GetSeatMap_JSON$$
CREATE PROCEDURE CMS_SP_Schedule_GetSeatMap_JSON(IN p_ScheduleId INT,
    OUT p_BackgroundImageUrl VARCHAR(500),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_GetSeatMap_JSON',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF; SELECT h.BackgroundImageUrl INTO p_BackgroundImageUrl FROM ShowSchedules s JOIN LocalScheduleSnapshots h ON h.ScheduleId=s.ScheduleId WHERE s.ScheduleId=p_ScheduleId; SELECT COALESCE(JSON_ARRAYAGG(JSON_OBJECT('SeatID',SeatID,'ShowSeatID',ShowSeatID,'SeatName',SeatName,'RowName',RowName,'SeatNumber',SeatNumber,'HallSeatTypeId',HallSeatTypeId,'SeatType',SeatType,'Color',Color,'CurrentPrice',CurrentPrice,'SeatStatus',SeatStatus,'HtmlCssClass',HtmlCssClass,'GridRow',GridRow,'GridColumn',GridColumn,'Pos_X',Pos_X,'Pos_Y',Pos_Y,'Width',Width,'Height',Height)),JSON_ARRAY()) AS SeatMapJson FROM LocalShowSeatRows WHERE ScheduleId=p_ScheduleId;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_SetPrice$$
CREATE PROCEDURE CMS_SP_Schedule_SetPrice(IN p_ScheduleId INT,
    IN p_PriceJson LONGTEXT,
    IN p_DynamicRuleIdsJson LONGTEXT,
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode BIGINT,
    OUT p_ResponseMessage VARCHAR(500))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_SetPrice',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;IF p_PriceJson IS NULL OR NOT JSON_VALID(p_PriceJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON giá không hợp lệ'; LEAVE main; END IF;IF JSON_TYPE(CAST(p_PriceJson AS JSON))<>'ARRAY' OR JSON_LENGTH(p_PriceJson)=0 THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Cần ít nhất một giá'; LEAVE main; END IF;IF p_DynamicRuleIdsJson IS NOT NULL AND p_DynamicRuleIdsJson<>'' AND (NOT JSON_VALID(p_DynamicRuleIdsJson) OR p_DynamicRuleIdsJson<>'[]') THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Quy tắc giá động chưa bật trong local'; LEAVE main; END IF;SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus<>'READY' OR LocalScheduleHasTransactions(p_ScheduleId) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Chỉ sửa giá trước mở bán và chưa có đơn hoặc giữ ghế'; LEAVE main; END IF;
 DROP TEMPORARY TABLE IF EXISTS LocalP2Prices;
 CREATE TEMPORARY TABLE LocalP2Prices AS SELECT * FROM JSON_TABLE(p_PriceJson,'$[*]' COLUMNS(ItemID INT PATH '$.ItemID' NULL ON EMPTY,Price DECIMAL(20,4) PATH '$.Price' NULL ON EMPTY)) t;
 IF EXISTS(SELECT 1 FROM LocalP2Prices t WHERE t.ItemID IS NULL OR t.Price IS NULL OR t.Price<0 OR t.Price<>FLOOR(t.Price) OR t.Price>9223372036854775807 OR NOT EXISTS(SELECT 1 FROM SchedulePrices p WHERE p.ScheduleId=p_ScheduleId AND p.ItemID=t.ItemID)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Item hoặc giá không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Prices GROUP BY ItemID HAVING COUNT(*)>1) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Item bị trùng'; LEAVE main; END IF; INSERT INTO SchedulePriceHistory(ScheduleId,ItemID,OldPrice,NewPrice,CreatedBy,Reason) SELECT p.ScheduleId,p.ItemID,p.Price,t.Price,p_ModifiedBy,'Cập nhật giá cơ bản' FROM SchedulePrices p JOIN LocalP2Prices t ON t.ItemID=p.ItemID WHERE p.ScheduleId=p_ScheduleId AND p.Price<>t.Price;
 UPDATE SchedulePrices p JOIN LocalP2Prices t ON t.ItemID=p.ItemID SET p.Price=t.Price,p.ValidFrom=NOW() WHERE p.ScheduleId=p_ScheduleId;
 INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'SET_PRICE',p_ModifiedBy);
 DROP TEMPORARY TABLE LocalP2Prices;
    
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_GetPriceHistory$$
CREATE PROCEDURE CMS_SP_Schedule_GetPriceHistory(IN p_ScheduleId INT,
    IN p_LogType VARCHAR(20),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_GetPriceHistory',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF; SELECT h.*,i.ItemName,h.NewPrice-h.OldPrice AS PriceDelta,'Giá cơ bản' AS LogTypeName,NULL AS RuleId,NULL AS RuleName,NULL AS RuleTypeName,NULL AS AdjustmentDesc FROM SchedulePriceHistory h JOIN Items i ON i.ItemID=h.ItemID WHERE h.ScheduleId=p_ScheduleId AND (p_LogType IS NULL OR p_LogType IN ('','ALL') OR h.LogType=p_LogType) ORDER BY h.HistoryID DESC;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_LockSeats$$
CREATE PROCEDURE CMS_SP_Schedule_LockSeats(IN p_ScheduleId INT,
    IN p_SeatIdsJson LONGTEXT,
    IN p_LockReason VARCHAR(200),
    IN p_LockedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_LockSeats',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus NOT IN ('READY','OPEN_SALE','PAUSED') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Trạng thái không cho phép khóa hoặc mở ghế'; LEAVE main; END IF;
IF p_SeatIdsJson IS NULL OR NOT JSON_VALID(p_SeatIdsJson) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='JSON ghế không hợp lệ'; LEAVE main; END IF;
IF JSON_TYPE(CAST(p_SeatIdsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Danh sách ghế phải là mảng'; LEAVE main; END IF;
DROP TEMPORARY TABLE IF EXISTS LocalP2Locks; CREATE TEMPORARY TABLE LocalP2Locks AS SELECT ID FROM JSON_TABLE(p_SeatIdsJson,'$[*]' COLUMNS(ID BIGINT PATH '$' ERROR ON ERROR)) t;
IF EXISTS(SELECT 1 FROM LocalP2Locks t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowSeats s WHERE s.ScheduleId=p_ScheduleId AND s.ShowSeatID=t.ID)) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Ghế không thuộc lịch'; LEAVE main; END IF;
IF EXISTS(SELECT 1 FROM LocalP2Locks GROUP BY ID HAVING COUNT(*)>1) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Ghế bị trùng'; LEAVE main; END IF;
IF EXISTS(SELECT 1 FROM ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.Status NOT IN ('AVAILABLE','BLOCKED')) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Không được thay đổi ghế đã giữ hoặc có vé'; LEAVE main; END IF;
IF COALESCE(TRIM(p_LockReason),'')='' AND EXISTS(SELECT 1 FROM ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.Status='AVAILABLE') THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Bắt buộc lý do khóa ghế'; LEAVE main; END IF;
INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Reason,Details)
 SELECT 'SHOW_SEAT',s.ShowSeatID,IF(t.ID IS NULL,'UNLOCK','LOCK'),p_LockedBy,IF(t.ID IS NULL,s.LockReason,p_LockReason),JSON_OBJECT('scheduleId',p_ScheduleId)
 FROM ShowSeats s LEFT JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.ScheduleId=p_ScheduleId AND ((s.Status='AVAILABLE' AND t.ID IS NOT NULL) OR (s.Status='BLOCKED' AND t.ID IS NULL));
 UPDATE ShowSeats s LEFT JOIN LocalP2Locks t ON t.ID=s.ShowSeatID SET s.Status='AVAILABLE',s.LockReason=NULL,s.LockedBy=NULL,s.LockedAt=NULL WHERE s.ScheduleId=p_ScheduleId AND s.Status='BLOCKED' AND t.ID IS NULL;
 UPDATE ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID SET s.Status='BLOCKED',s.LockReason=p_LockReason,s.LockedBy=p_LockedBy,s.LockedAt=NOW() WHERE s.ScheduleId=p_ScheduleId AND s.Status='AVAILABLE';
 INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy) VALUES(p_ScheduleId,'LOCK_SNAPSHOT',p_LockReason,p_LockedBy);

DROP TEMPORARY TABLE LocalP2Locks;
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_UnlockSeats$$
CREATE PROCEDURE CMS_SP_Schedule_UnlockSeats(IN p_ScheduleId INT,
    IN p_SeatIdsJson LONGTEXT,
    IN p_UnlockedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_UnlockSeats',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus NOT IN ('READY','OPEN_SALE','PAUSED') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Trạng thái không cho phép khóa hoặc mở ghế'; LEAVE main; END IF;
IF p_SeatIdsJson IS NULL OR NOT JSON_VALID(p_SeatIdsJson) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='JSON ghế không hợp lệ'; LEAVE main; END IF;
IF JSON_TYPE(CAST(p_SeatIdsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Danh sách ghế phải là mảng'; LEAVE main; END IF;
DROP TEMPORARY TABLE IF EXISTS LocalP2Locks; CREATE TEMPORARY TABLE LocalP2Locks AS SELECT ID FROM JSON_TABLE(p_SeatIdsJson,'$[*]' COLUMNS(ID BIGINT PATH '$' ERROR ON ERROR)) t;
IF EXISTS(SELECT 1 FROM LocalP2Locks t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowSeats s WHERE s.ScheduleId=p_ScheduleId AND s.ShowSeatID=t.ID)) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Ghế không thuộc lịch'; LEAVE main; END IF;
IF EXISTS(SELECT 1 FROM LocalP2Locks GROUP BY ID HAVING COUNT(*)>1) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Ghế bị trùng'; LEAVE main; END IF;
IF EXISTS(SELECT 1 FROM ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.Status<>'BLOCKED') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Chỉ mở ghế đang khóa'; LEAVE main; END IF;
INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Reason,Details) SELECT 'SHOW_SEAT',s.ShowSeatID,'UNLOCK',p_UnlockedBy,s.LockReason,JSON_OBJECT('scheduleId',p_ScheduleId) FROM ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.ScheduleId=p_ScheduleId;
 UPDATE ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID SET s.Status='AVAILABLE',s.LockReason=NULL,s.LockedBy=NULL,s.LockedAt=NULL WHERE s.ScheduleId=p_ScheduleId;
 INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'UNLOCK_SEATS',p_UnlockedBy);
DROP TEMPORARY TABLE LocalP2Locks;
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_Delete$$
CREATE PROCEDURE CMS_SP_Schedule_Delete(IN p_ScheduleId INT,
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_Delete',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus<>'READY' OR LocalScheduleHasTransactions(p_ScheduleId) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Không thể xóa lịch đã hoạt động'; LEAVE main; END IF;
UPDATE ShowSchedules SET IsDeleted=1,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'DELETE',p_ModifiedBy);
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_ChangeStatus$$
CREATE PROCEDURE CMS_SP_Schedule_ChangeStatus(IN p_ScheduleId INT,
    IN p_Status VARCHAR(20),
    IN p_CancelReason VARCHAR(500),
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_ChangeStatus',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF p_Status='CANCELED' THEN
IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus IN ('RUNNING','ENDED','CANCELED') OR LocalScheduleHasTransactions(p_ScheduleId) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Chỉ hủy lịch chưa diễn và chưa có đơn hoặc giữ ghế'; LEAVE main; END IF;
IF COALESCE(TRIM(p_CancelReason),'')='' THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Bắt buộc lý do hủy'; LEAVE main; END IF;
UPDATE ShowSchedules SET Status='CANCELED',LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy) VALUES(p_ScheduleId,'CANCEL',p_CancelReason,p_ModifiedBy); COMMIT; LEAVE main; END IF;
IF p_Status IS NULL OR p_Status NOT IN ('READY','OPEN_SALE','PAUSED','SOLD_OUT','CLOSE_SALE','RUNNING','ENDED') THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Trạng thái không hợp lệ'; LEAVE main; END IF;
IF effectiveStatus IN ('CANCELED','ENDED') AND p_Status<>effectiveStatus THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Lịch đã kết thúc'; LEAVE main; END IF;
IF p_Status IN ('OPEN_SALE','PAUSED') AND (effectiveStatus NOT IN ('READY','OPEN_SALE','PAUSED') OR NOW()<(SELECT OpenSaleTime FROM ShowSchedules WHERE ScheduleId=p_ScheduleId) OR NOW()>=(SELECT CloseSaleTime FROM ShowSchedules WHERE ScheduleId=p_ScheduleId)) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Ngoài thời gian mở bán'; LEAVE main; END IF;
IF p_Status NOT IN ('OPEN_SALE','PAUSED','SOLD_OUT') AND p_Status<>effectiveStatus THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Không cho phép chuyển ngược thời gian'; LEAVE main; END IF;
IF p_Status='SOLD_OUT' AND (effectiveStatus NOT IN ('OPEN_SALE','SOLD_OUT') OR EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status='AVAILABLE') OR NOT EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status IN ('SOLD','PAID','CHECKED_IN'))) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Ghế khóa không phải vé đã bán'; LEAVE main; END IF;
UPDATE ShowSchedules SET Status=p_Status,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy) VALUES(p_ScheduleId,'STATUS',p_Status,p_ModifiedBy);
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_AutoUpdateStatus$$
CREATE PROCEDURE CMS_SP_Schedule_AutoUpdateStatus(OUT p_ResponseCode INT)
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_AutoUpdateStatus',localErrorNumber,localErrorState); SET p_ResponseCode=-99; END;
 SET p_ResponseCode=1;
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy)
 SELECT ScheduleId,'AUTO_STATUS',CONCAT(Status,' -> ',LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime)),'local-clock' FROM ShowSchedules WHERE NOT IsDeleted AND Status<>LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime);
 UPDATE ShowSchedules SET Status=LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime),LastModify=NOW(),ModifiedBy='local-clock' WHERE NOT IsDeleted AND Status<>LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime);
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS SP_Location_GetCountries$$
CREATE PROCEDURE SP_Location_GetCountries()
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_Location_GetCountries',localErrorNumber,localErrorState); RESIGNAL; END;
    
    
    SELECT * FROM Countries ORDER BY CountryID;
    
END$$

DROP PROCEDURE IF EXISTS SP_Location_GetProvinces$$
CREATE PROCEDURE SP_Location_GetProvinces(IN p_CountryID INT)
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_Location_GetProvinces',localErrorNumber,localErrorState); RESIGNAL; END;
    
    
    SELECT *,CAST(ProvinceID AS CHAR) AS ProvinceCode,'PROVINCE' AS Type FROM Provinces WHERE p_CountryID IS NULL OR p_CountryID=0 OR CountryID=p_CountryID ORDER BY ProvinceID;
    
END$$

DROP PROCEDURE IF EXISTS SP_Location_GetWards$$
CREATE PROCEDURE SP_Location_GetWards(IN p_ProvinceID INT)
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_Location_GetWards',localErrorNumber,localErrorState); RESIGNAL; END;
    
    
    SELECT *,CAST(WardID AS CHAR) AS WardCode,'WARD' AS Type FROM Wards WHERE p_ProvinceID IS NULL OR p_ProvinceID=0 OR ProvinceID=p_ProvinceID ORDER BY WardID;
    
END$$

DROP PROCEDURE IF EXISTS SP_ShowCategory_GetList$$
CREATE PROCEDURE SP_ShowCategory_GetList(OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_ShowCategory_GetList',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    SELECT c.*,(SELECT COUNT(*) FROM ShowCategoryMapping m JOIN Shows sh ON sh.ShowID=m.ShowID WHERE m.CategoryID=c.CategoryID AND NOT sh.IsDeleted AND sh.Status='READY') AS ShowCount FROM ShowCategories c ORDER BY c.CategoryID;
    
END$$

DROP PROCEDURE IF EXISTS SP_B2C_GetHomeShows$$
CREATE PROCEDURE SP_B2C_GetHomeShows(IN p_Limit INT,
    IN p_CategoryID INT)
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    DECLARE limitValue INT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_B2C_GetHomeShows',localErrorNumber,localErrorState); RESIGNAL; END;
    
    
    SET limitValue=LEAST(GREATEST(COALESCE(p_Limit,10),1),50); SELECT sh.*,sh.CategoryNames AS ListCategoryName FROM LocalPublicShowRows sh WHERE NOT sh.IsDeleted AND sh.Status='READY' AND sh.NearestScheduleId IS NOT NULL AND (COALESCE(p_CategoryID,0)=0 OR EXISTS(SELECT 1 FROM ShowCategoryMapping m WHERE m.ShowID=sh.ShowID AND m.CategoryID=p_CategoryID)) ORDER BY sh.NearestScheduleTime,sh.ShowID LIMIT limitValue;
    
END$$

DROP PROCEDURE IF EXISTS SP_Show_GetUpcoming$$
CREATE PROCEDURE SP_Show_GetUpcoming(IN p_Limit INT)
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    DECLARE limitValue INT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_Show_GetUpcoming',localErrorNumber,localErrorState); RESIGNAL; END;
    
    
    SET limitValue=LEAST(GREATEST(COALESCE(p_Limit,10),1),100); SELECT sh.* FROM LocalShowRows sh WHERE NOT sh.IsDeleted AND sh.Status='READY' AND sh.NearestScheduleTime IS NOT NULL ORDER BY sh.NearestScheduleTime,sh.ShowID LIMIT limitValue;
    
END$$

DROP PROCEDURE IF EXISTS SP_Show_GetListForDropdown$$
CREATE PROCEDURE SP_Show_GetListForDropdown(IN p_Keyword VARCHAR(100),
    OUT p_ResponseCode BIGINT,
    OUT p_ResponseMessage VARCHAR(500))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_Show_GetListForDropdown',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    SELECT sh.* FROM LocalShowRows sh WHERE NOT sh.IsDeleted AND sh.Status='READY' AND (p_Keyword IS NULL OR p_Keyword='' OR sh.ShowName LIKE CONCAT('%',p_Keyword,'%') OR sh.ShowCode LIKE CONCAT('%',p_Keyword,'%')) ORDER BY sh.ShowName,sh.ShowID;
    
END$$

DROP PROCEDURE IF EXISTS SP_ShowSchedule_GetListForDropdown$$
CREATE PROCEDURE SP_ShowSchedule_GetListForDropdown(IN p_ShowID INT,
    IN p_FromDate DATETIME,
    IN p_ToDate DATETIME,
    OUT p_ResponseCode BIGINT,
    OUT p_ResponseMessage VARCHAR(500))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_ShowSchedule_GetListForDropdown',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    SELECT s.*,s.ScheduleId AS ScheduleID,s.StartTime AS ShowDate,s.HallName AS Name FROM LocalScheduleRows s WHERE NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED') AND EXISTS(SELECT 1 FROM Shows sh WHERE sh.ShowID=s.ShowID AND NOT sh.IsDeleted AND sh.Status='READY') AND EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=s.HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE') AND (COALESCE(p_ShowID,0)=0 OR s.ShowID=p_ShowID) AND (p_FromDate IS NULL OR s.StartTime>=p_FromDate) AND (p_ToDate IS NULL OR s.StartTime<=p_ToDate) ORDER BY s.StartTime,s.ScheduleId;
    
END$$

DROP PROCEDURE IF EXISTS SP_B2C_GetShowDetail$$
CREATE PROCEDURE SP_B2C_GetShowDetail(IN p_ShowID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_B2C_GetShowDetail',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM Shows sh WHERE sh.ShowID=p_ShowID AND NOT sh.IsDeleted AND sh.Status='READY') THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Show không tồn tại'; LEAVE main; END IF; SELECT sh.*,sh.CategoryNames AS ListCategoryName,(SELECT s.HallName FROM LocalPublicScheduleRows s WHERE s.ScheduleId=sh.NearestScheduleId) AS NearestHallName FROM LocalPublicShowRows sh WHERE sh.ShowID=p_ShowID; SELECT s.ScheduleId,s.StartTime,s.HallName,s.AvailableSeats FROM LocalPublicScheduleRows s WHERE s.ShowID=p_ShowID ORDER BY s.StartTime,s.ScheduleId;
    
END$$

DROP PROCEDURE IF EXISTS SP_B2C_GetShowSchedules$$
CREATE PROCEDURE SP_B2C_GetShowSchedules(IN p_ShowID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_B2C_GetShowSchedules',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    SELECT s.* FROM LocalScheduleRows s WHERE s.ShowID=p_ShowID AND NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED') AND EXISTS(SELECT 1 FROM Shows sh WHERE sh.ShowID=s.ShowID AND NOT sh.IsDeleted AND sh.Status='READY') AND EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=s.HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE') ORDER BY s.StartTime,s.ScheduleId;
    
END$$

DROP PROCEDURE IF EXISTS SP_B2C_GetScheduleCalendar$$
CREATE PROCEDURE SP_B2C_GetScheduleCalendar(IN p_Year INT,
    IN p_Month INT,
    IN p_ShowID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_B2C_GetScheduleCalendar',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF p_Year IS NULL OR p_Year<2000 OR p_Year>2200 OR p_Month IS NULL OR p_Month<1 OR p_Month>12 THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF; SELECT DATE(s.StartTime) AS PerformDate,COUNT(*) AS ScheduleCount FROM LocalScheduleRows s WHERE NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED') AND EXISTS(SELECT 1 FROM Shows sh WHERE sh.ShowID=s.ShowID AND NOT sh.IsDeleted AND sh.Status='READY') AND EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=s.HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE') AND YEAR(s.StartTime)=p_Year AND MONTH(s.StartTime)=p_Month AND (COALESCE(p_ShowID,0)=0 OR s.ShowID=p_ShowID) GROUP BY DATE(s.StartTime) ORDER BY PerformDate; SELECT s.* FROM LocalScheduleRows s WHERE NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED') AND EXISTS(SELECT 1 FROM Shows sh WHERE sh.ShowID=s.ShowID AND NOT sh.IsDeleted AND sh.Status='READY') AND EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=s.HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE') AND YEAR(s.StartTime)=p_Year AND MONTH(s.StartTime)=p_Month AND (COALESCE(p_ShowID,0)=0 OR s.ShowID=p_ShowID) ORDER BY s.StartTime,s.ScheduleId;
    
END$$

DROP PROCEDURE IF EXISTS SP_Show_GetList_Active$$
CREATE PROCEDURE SP_Show_GetList_Active(IN p_PageIndex INT,
    IN p_PageSize INT,
    IN p_CategoryID INT,
    IN p_Keyword VARCHAR(200),
    IN p_ProvinceId INT,
    IN p_VenueId INT,
    IN p_ShowDate DATE,
    IN p_FromDate DATE,
    IN p_ToDate DATE,
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_Show_GetList_Active',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords=0; SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageIndex>100000 THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF; SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize; SELECT COUNT(*) INTO p_TotalRecords FROM LocalShowRows sh WHERE NOT sh.IsDeleted AND sh.Status='READY' AND (p_Keyword IS NULL OR p_Keyword='' OR sh.ShowName LIKE CONCAT('%',p_Keyword,'%')) AND (COALESCE(p_CategoryID,0)=0 OR EXISTS(SELECT 1 FROM ShowCategoryMapping m WHERE m.ShowID=sh.ShowID AND m.CategoryID=p_CategoryID)) AND EXISTS(SELECT 1 FROM LocalScheduleRows s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED') AND EXISTS(SELECT 1 FROM Shows sh WHERE sh.ShowID=s.ShowID AND NOT sh.IsDeleted AND sh.Status='READY') AND EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=s.HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE') AND s.StartTime>=NOW() AND (COALESCE(p_ProvinceId,0)=0 OR s.ProvinceId=p_ProvinceId) AND (COALESCE(p_VenueId,0)=0 OR s.VenueId=p_VenueId) AND (p_ShowDate IS NULL OR DATE(s.StartTime)=p_ShowDate) AND (p_FromDate IS NULL OR DATE(s.StartTime)>=p_FromDate) AND (p_ToDate IS NULL OR DATE(s.StartTime)<=p_ToDate)); SELECT sh.*,sh.NearestScheduleTime AS NextShowTime,(SELECT s.VenueName FROM LocalScheduleRows s WHERE s.ScheduleId=sh.NearestScheduleId) AS VenueName,(SELECT s.VenueAddr FROM LocalScheduleRows s WHERE s.ScheduleId=sh.NearestScheduleId) AS VenueAddr,(SELECT s.ProvinceName FROM LocalScheduleRows s WHERE s.ScheduleId=sh.NearestScheduleId) AS ProvinceName FROM LocalShowRows sh WHERE NOT sh.IsDeleted AND sh.Status='READY' AND (p_Keyword IS NULL OR p_Keyword='' OR sh.ShowName LIKE CONCAT('%',p_Keyword,'%')) AND (COALESCE(p_CategoryID,0)=0 OR EXISTS(SELECT 1 FROM ShowCategoryMapping m WHERE m.ShowID=sh.ShowID AND m.CategoryID=p_CategoryID)) AND EXISTS(SELECT 1 FROM LocalScheduleRows s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED') AND EXISTS(SELECT 1 FROM Shows sh WHERE sh.ShowID=s.ShowID AND NOT sh.IsDeleted AND sh.Status='READY') AND EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=s.HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE') AND s.StartTime>=NOW() AND (COALESCE(p_ProvinceId,0)=0 OR s.ProvinceId=p_ProvinceId) AND (COALESCE(p_VenueId,0)=0 OR s.VenueId=p_VenueId) AND (p_ShowDate IS NULL OR DATE(s.StartTime)=p_ShowDate) AND (p_FromDate IS NULL OR DATE(s.StartTime)>=p_FromDate) AND (p_ToDate IS NULL OR DATE(s.StartTime)<=p_ToDate)) ORDER BY sh.NearestScheduleTime,sh.ShowID LIMIT pageSize OFFSET skipRows;
    
END$$

DROP PROCEDURE IF EXISTS SP_B2C_Location_GetDropdown$$
CREATE PROCEDURE SP_B2C_Location_GetDropdown(OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_B2C_Location_GetDropdown',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords=0; SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    SELECT COUNT(*) INTO p_TotalRecords FROM (SELECT p.ProvinceID AS ProvinceId,p.ProvinceName,p.ProvinceName AS RawProvinceName,CAST(p.ProvinceID AS CHAR) AS Code,'PROVINCE' AS Type,(SELECT COUNT(*) FROM Venues v WHERE v.ProvinceId=p.ProvinceID AND NOT v.IsDeleted AND v.Status='ACTIVE') AS TotalVenues,(SELECT COUNT(DISTINCT s.ShowID) FROM LocalScheduleRows s WHERE s.ProvinceId=p.ProvinceID AND NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED') AND EXISTS(SELECT 1 FROM Shows sh WHERE sh.ShowID=s.ShowID AND NOT sh.IsDeleted AND sh.Status='READY') AND EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=s.HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE')) AS ActiveShowCount FROM Provinces p WHERE EXISTS(SELECT 1 FROM Venues v WHERE v.ProvinceId=p.ProvinceID AND NOT v.IsDeleted AND v.Status='ACTIVE')) q; SELECT p.ProvinceID AS ProvinceId,p.ProvinceName,p.ProvinceName AS RawProvinceName,CAST(p.ProvinceID AS CHAR) AS Code,'PROVINCE' AS Type,(SELECT COUNT(*) FROM Venues v WHERE v.ProvinceId=p.ProvinceID AND NOT v.IsDeleted AND v.Status='ACTIVE') AS TotalVenues,(SELECT COUNT(DISTINCT s.ShowID) FROM LocalScheduleRows s WHERE s.ProvinceId=p.ProvinceID AND NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED') AND EXISTS(SELECT 1 FROM Shows sh WHERE sh.ShowID=s.ShowID AND NOT sh.IsDeleted AND sh.Status='READY') AND EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=s.HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE')) AS ActiveShowCount FROM Provinces p WHERE EXISTS(SELECT 1 FROM Venues v WHERE v.ProvinceId=p.ProvinceID AND NOT v.IsDeleted AND v.Status='ACTIVE') ORDER BY p.ProvinceID;
    
END$$

DROP PROCEDURE IF EXISTS SP_B2C_Venue_GetDropdown$$
CREATE PROCEDURE SP_B2C_Venue_GetDropdown(IN p_ProvinceId INT,
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_B2C_Venue_GetDropdown',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords=0; SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    SELECT COUNT(*) INTO p_TotalRecords FROM Venues v WHERE NOT v.IsDeleted AND v.Status='ACTIVE' AND (COALESCE(p_ProvinceId,0)=0 OR v.ProvinceId=p_ProvinceId); SELECT v.*,p.ProvinceName,(SELECT COUNT(DISTINCT s.ShowID) FROM LocalScheduleRows s WHERE s.VenueId=v.VenueID AND NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED') AND EXISTS(SELECT 1 FROM Shows sh WHERE sh.ShowID=s.ShowID AND NOT sh.IsDeleted AND sh.Status='READY') AND EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=s.HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE')) AS ActiveShowCount FROM LocalVenueRows v LEFT JOIN Provinces p ON p.ProvinceID=v.ProvinceId WHERE NOT v.IsDeleted AND v.Status='ACTIVE' AND (COALESCE(p_ProvinceId,0)=0 OR v.ProvinceId=p_ProvinceId) ORDER BY v.VenueID;
    
END$$

DROP PROCEDURE IF EXISTS SP_GetScheduleDetail$$
CREATE PROCEDURE SP_GetScheduleDetail(IN p_ScheduleId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_GetScheduleDetail',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF; SELECT s.*,s.AvailableSeats AS SeatsAvailable,s.BlockedSeats AS LockedSeats FROM LocalScheduleRows s WHERE s.ScheduleId=p_ScheduleId;
    
END$$

DROP PROCEDURE IF EXISTS SP_GetScheduleDetailForSale$$
CREATE PROCEDURE SP_GetScheduleDetailForSale(IN p_ScheduleId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_GetScheduleDetailForSale',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;IF NOT EXISTS(SELECT 1 FROM LocalScheduleRows s WHERE s.ScheduleId=p_ScheduleId AND s.Status IN ('OPEN_SALE','PAUSED') AND NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED') AND EXISTS(SELECT 1 FROM Shows sh WHERE sh.ShowID=s.ShowID AND NOT sh.IsDeleted AND sh.Status='READY') AND EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=s.HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE')) THEN  SET p_ResponseCode=-2; SET p_ResponseMessage='Chưa mở bán'; LEAVE main; END IF; SELECT s.*,s.AvailableSeats AS SeatsAvailable,s.BlockedSeats AS LockedSeats FROM LocalScheduleRows s WHERE s.ScheduleId=p_ScheduleId;
    
END$$

DROP PROCEDURE IF EXISTS SP_GetShowSeatMap_JSON$$
CREATE PROCEDURE SP_GetShowSeatMap_JSON(IN p_IsJson TINYINT(1),
    IN p_ScheduleId INT,
    OUT p_BackgroundImageUrl VARCHAR(500),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_GetShowSeatMap_JSON',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF; SELECT h.BackgroundImageUrl INTO p_BackgroundImageUrl FROM LocalScheduleSnapshots h JOIN ShowSchedules s ON s.ScheduleId=h.ScheduleId WHERE s.ScheduleId=p_ScheduleId;
 IF COALESCE(p_IsJson,0)=0 THEN SELECT * FROM LocalShowSeatRows WHERE ScheduleId=p_ScheduleId ORDER BY RowName,SeatNumber;
 ELSE SELECT COALESCE(JSON_ARRAYAGG(JSON_OBJECT('SeatID',SeatID,'ShowSeatID',ShowSeatID,'SeatName',SeatName,'RowName',RowName,'SeatNumber',SeatNumber,'SeatType',SeatType,'Color',Color,'CurrentPrice',CurrentPrice,'SeatStatus',SeatStatus,'Pos_X',Pos_X,'Pos_Y',Pos_Y,'Width',Width,'Height',Height)),JSON_ARRAY()) AS SeatMapJson FROM LocalShowSeatRows WHERE ScheduleId=p_ScheduleId; END IF;
    
END$$

DROP PROCEDURE IF EXISTS SP_GetItemsForSaleBySchedule$$
CREATE PROCEDURE SP_GetItemsForSaleBySchedule(IN p_ScheduleID BIGINT,
    OUT p_ResponseCode BIGINT,
    OUT p_ResponseMessage VARCHAR(500))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_GetItemsForSaleBySchedule',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF; SELECT t.ItemID,t.SeatTypeName AS SeatType,t.Color,t.DefaultPrice AS OriginalPrice,p.Price AS BasePrice,p.Price AS DynamicPrice,NULL AS AppliedRuleId FROM SchedulePrices p JOIN LocalScheduleTypeSnapshots t ON t.ItemID=p.ItemID AND t.ScheduleId=p.ScheduleId WHERE p.ScheduleId=p_ScheduleID ORDER BY t.SortOrder,t.HallSeatTypeId;
    
END$$

DROP PROCEDURE IF EXISTS SP_Item_GetListALL$$
CREATE PROCEDURE SP_Item_GetListALL(IN p_Keyword VARCHAR(255),
    IN p_ItemType INT,
    OUT p_TotalRecords INT)
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_Item_GetListALL',localErrorNumber,localErrorState); RESIGNAL; END;
    SET p_TotalRecords=0;
    
    SELECT COUNT(*) INTO p_TotalRecords FROM Items WHERE NOT IsDeleted AND Status=1 AND (p_Keyword IS NULL OR p_Keyword='' OR ItemName LIKE CONCAT('%',p_Keyword,'%')) AND (COALESCE(p_ItemType,0)=0 OR ItemType=p_ItemType); SELECT i.ItemID,i.ItemCode,i.ItemName,i.ItemType AS ItemTypeId,'Vé ghế' AS ItemTypeName,NULL AS ItemDescription,i.Status,i.CreatedAt,NULL AS ModifiedBy,COALESCE((SELECT MAX(t.DefaultPrice) FROM HallSeatType t WHERE t.ItemID=i.ItemID AND NOT t.IsDeleted),0) AS DefaultPrice,0 AS VariantCount,0 AS ComboChildCount FROM Items i WHERE NOT i.IsDeleted AND i.Status=1 AND (p_Keyword IS NULL OR p_Keyword='' OR i.ItemName LIKE CONCAT('%',p_Keyword,'%')) AND (COALESCE(p_ItemType,0)=0 OR i.ItemType=p_ItemType) ORDER BY i.ItemID;
    
END$$
DROP PROCEDURE IF EXISTS CMS_SP_Schedule_Cancel$$
CREATE PROCEDURE CMS_SP_Schedule_Cancel(IN p_ScheduleId INT,IN p_CancelReason VARCHAR(255),IN p_ModifiedBy VARCHAR(50),OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_Cancel',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus IN ('RUNNING','ENDED','CANCELED') OR LocalScheduleHasTransactions(p_ScheduleId) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Chỉ hủy lịch chưa diễn và chưa có đơn hoặc giữ ghế'; LEAVE main; END IF;
IF COALESCE(TRIM(p_CancelReason),'')='' THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Bắt buộc lý do hủy'; LEAVE main; END IF;
UPDATE ShowSchedules SET Status='CANCELED',LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy) VALUES(p_ScheduleId,'CANCEL',p_CancelReason,p_ModifiedBy);
 COMMIT;
END$$
DELIMITER ;
