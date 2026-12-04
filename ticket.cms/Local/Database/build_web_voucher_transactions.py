"""Generate approved047 from the established local routines, with explicit voucher transaction changes."""
import re
from pathlib import Path

ROOT=Path(__file__).resolve().parent


def generate():
    orders=(ROOT/'038-web-orders.sql').read_text(encoding='utf-8')
    core=re.search(r'CREATE PROCEDURE LocalWeb_Order_Execute\(.*?\nEND\$\$',orders,re.S).group()
    header=core[:core.index('\nmain:')]
    old_hash="SET requestHash=SHA2(CAST(JSON_ARRAY(p_Operation,p_TargetId,p_Revision,p_Amount,p_Reference,p_Reason) AS CHAR),256);"
    assert old_hash in core
    core=core.replace('CREATE PROCEDURE LocalWeb_Order_Execute(', 'CREATE PROCEDURE LocalWeb_Order_ExecuteVoucher(',1)
    core=core.replace(' OUT p_HttpStatus INT',' IN p_VoucherCode VARCHAR(50),OUT p_HttpStatus INT',1)
    core=core.replace(' DECLARE holdKey CHAR(36);',' DECLARE couponKey BIGINT DEFAULT NULL; DECLARE discountValue BIGINT DEFAULT 0;\n DECLARE holdKey CHAR(36);',1)
    core=core.replace(old_hash,"SET p_VoucherCode=UPPER(TRIM(COALESCE(p_VoucherCode,'')));\n "+old_hash+"\n IF p_Operation='CREATE' AND p_VoucherCode<>'' THEN SET requestHash=SHA2(CAST(JSON_ARRAY(p_Operation,p_TargetId,p_Revision,p_Amount,p_Reference,p_Reason,p_VoucherCode) AS CHAR),256); END IF;",1)
    create_anchor="  SET orderKey=UUID();"
    assert create_anchor in core
    core=core.replace(create_anchor,"""  IF p_VoucherCode<>'' THEN
   SELECT VoucherID INTO couponKey FROM Vouchers WHERE VoucherCode=p_VoucherCode AND NOT IsDeleted FOR UPDATE;
   IF couponKey IS NULL OR deadline<=LocalWeb_UtcNow() OR NOT COALESCE(LocalWeb_VoucherAllowed(couponKey,customerKey,scheduleKey,amountValue,LocalWeb_UtcNow()),FALSE) THEN
    ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Ưu đãi không còn đủ điều kiện hoặc đã hết lượt'; LEAVE main;
   END IF;
   SET discountValue=LocalWeb_VoucherDiscount(couponKey,amountValue);
  END IF;
"""+create_anchor,1)
    core=core.replace('CustomerName,Email,Phone,TotalAmount,CreatedAtUtc,ExpiresAtUtc)', 'CustomerName,Email,Phone,TotalAmount,DiscountAmount,VoucherID,VoucherCode,CreatedAtUtc,ExpiresAtUtc)',1)
    core=core.replace("'PENDING_LOCAL',Fullname,Email,Phone,amountValue,LocalWeb_UtcNow(),deadline", "'PENDING_LOCAL',Fullname,Email,Phone,amountValue-discountValue,discountValue,couponKey,NULLIF(p_VoucherCode,''),LocalWeb_UtcNow(),deadline",1)
    seats_anchor='  INSERT INTO LocalWebOrderSeats SELECT orderKey,SeatId,ScheduleId,SeatName,ItemId,Price FROM LocalWebHoldSeats WHERE HoldId=holdKey AND Selected;'
    assert seats_anchor in core
    core=core.replace(seats_anchor,seats_anchor+"""
  IF couponKey IS NOT NULL THEN
   INSERT INTO LocalWebVoucherUsage(VoucherID,OrderId,UserId,DiscountAmount,ReservedDay,State,ReservedAtUtc,ExpiresAtUtc)
    VALUES(couponKey,orderKey,customerKey,discountValue,DATE(LocalWeb_UtcNow()+INTERVAL 7 HOUR),'RESERVED',LocalWeb_UtcNow(),deadline);
  END IF;""",1)
    amount_anchor='  IF p_Amount<>amountValue OR amountValue<>(SELECT TotalAmount FROM LocalWebOrders WHERE OrderId=orderKey)'
    assert amount_anchor in core
    core=core.replace(amount_anchor,'  SET amountValue=amountValue-(SELECT DiscountAmount FROM LocalWebOrders WHERE OrderId=orderKey);\n'+amount_anchor,1)
    wrapper=header+"""
BEGIN
 CALL LocalWeb_Order_ExecuteVoucher(p_Operation,p_UserId,p_SessionId,p_TargetId,p_RequestId,p_Revision,p_ActorId,p_Actor,p_Amount,p_Reference,p_Reason,NULL,p_HttpStatus,p_ResponseCode,p_ResponseMessage);
END$$"""
    create="""CREATE PROCEDURE LocalWeb_Order_CreateVoucherOrder(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_HoldId CHAR(36),IN p_RequestId CHAR(36),IN p_Revision BIGINT,IN p_VoucherCode VARCHAR(50),OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
BEGIN
 CALL LocalWeb_Order_ExecuteVoucher('CREATE',p_UserId,p_SessionId,p_HoldId,p_RequestId,p_Revision,0,NULL,NULL,NULL,NULL,p_VoucherCode,p_HttpStatus,p_ResponseCode,p_ResponseMessage);
END$$"""
    order_json=re.search(r'CREATE FUNCTION LocalWeb_OrderJson\(.*?\nEND\$\$',orders,re.S).group()
    assert "'TotalAmount',o.TotalAmount," in order_json
    order_json=order_json.replace("'TotalAmount',o.TotalAmount,","'TotalAmount',o.TotalAmount,'SubtotalAmount',o.SubtotalAmount,'DiscountAmount',o.DiscountAmount,'VoucherCode',o.VoucherCode,",1)
    generated=['USE ticket_local;','-- Approved19/11 contract23: same transaction for quota/receipt/order/seats/tickets. Old signatures and no-voucher hashes preserved.','DELIMITER $$',core,'DROP PROCEDURE LocalWeb_Order_Execute$$',wrapper,create,'DROP FUNCTION LocalWeb_OrderJson$$',order_json]
    for name,filename in [('LocalWeb_Vnpay_CreateAttempt','041-web-vnpay-offline.sql'),('LocalWeb_Vnpay_CreateAutoAttempt','042-web-vnpay-auto-issue.sql'),('LocalWeb_Vnpay_RecordReceiptAndIssue','042-web-vnpay-auto-issue.sql')]:
        text=(ROOT/filename).read_text(encoding='utf-8')
        routine=re.search(r'CREATE PROCEDURE '+name+r'\(.*?\nEND\$\$',text,re.S).group()
        assert '(SELECT SUM(Price) FROM LocalWebOrderSeats WHERE OrderId=' in routine
        routine=re.sub(r'\(SELECT SUM\(Price\) FROM LocalWebOrderSeats WHERE OrderId=(p_OrderId|orderKey)\)',r'((SELECT SUM(Price) FROM LocalWebOrderSeats WHERE OrderId=\1)-(SELECT DiscountAmount FROM LocalWebOrders WHERE OrderId=\1))',routine)
        generated.extend(['DROP PROCEDURE '+name+'$$',routine])
    generated.extend(['DELIMITER ;',"INSERT INTO SchemaVersions(Version,Description) VALUES('30','Atomic local voucher order creation and manual/offline confirmation');",''])
    return '\n'.join(generated)


if __name__=='__main__':
    (ROOT/'047-web-voucher-transactions.sql').write_text(generate(),encoding='utf-8')
